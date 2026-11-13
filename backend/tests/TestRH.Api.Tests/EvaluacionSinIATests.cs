using System.Net;
using System.Net.Http.Json;
using TestRH.Application.IA;
using TestRH.Application.Psicometria;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

/// <summary>
/// IA-06, RNF-04 y RF-05: con el proveedor de IA caído, la evaluación entera (asignación, consentimiento, rendición,
/// retoma, envío, corrección y validez) funciona sin error y sin una sola llamada al proveedor; solo el informe queda
/// NoDisponible. Contraste contra el puesto todavía no existe en dev (C-6 provisorio sin rango requerido). Datos FICTICIOS.
/// </summary>
public class EvaluacionSinIATests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    [Theory]
    [InlineData("conexion-rechazada")]
    [InlineData("cuota-429")]
    public async Task Con_la_IA_caida_la_evaluacion_completa_se_rinde_y_corrige_sin_error(string caida)
    {
        var manejador = new ManejadorProgramable(caida == "cuota-429"
            ? ManejadorProgramable.Status(HttpStatusCode.TooManyRequests)
            : ManejadorProgramable.ConexionRechazada);
        var app = EscenarioIA.ConGemini(factory, manejador);

        // 1. Asignación: el reclutador crea un cuestionario FICTICIO con umbrales de validez y lo asigna.
        var e = await EscenarioValidez.AsignarAsync(app.CreateClient);
        Assert.Equal(EstadosEvaluacion.Asignada, e.Asignada.Estado);
        var url = $"/api/mis-evaluaciones/{e.Asignada.Id}";

        // 2. Consentimiento: sin aceptar no inicia; aceptando, pasa a EnCurso.
        var sinConsentimiento = await e.Candidato.PostAsJsonAsync($"{url}/iniciar", new IniciarEvaluacionRequest(false, true));
        Assert.Equal(HttpStatusCode.BadRequest, sinConsentimiento.StatusCode);
        var iniciar = await e.Candidato.PostAsJsonAsync($"{url}/iniciar", new IniciarEvaluacionRequest(true, true));
        Assert.Equal(HttpStatusCode.OK, iniciar.StatusCode);
        var vista = (await iniciar.Content.ReadFromJsonAsync<EvaluacionParaRendirDto>())!;
        Assert.Equal(EstadosEvaluacion.EnCurso, vista.Estado);

        // 3. Rendición con retoma: responde la mitad, consulta y sigue donde quedó.
        var mitad = vista.Items.Count / 2;
        foreach (var item in vista.Items.Take(mitad))
            Assert.Equal(HttpStatusCode.OK, (await e.Candidato.PutAsJsonAsync($"{url}/respuestas",
                new GuardarRespuestaRequest(item.Id, item.Opciones[0].Id, 400))).StatusCode);
        var retoma = (await e.Candidato.GetFromJsonAsync<EvaluacionParaRendirDto>(url))!;
        Assert.Equal(mitad, retoma.Respuestas.Count);
        Assert.Equal(vista.Items[mitad].Id, retoma.SiguienteItemId);
        foreach (var item in vista.Items.Skip(mitad))
            Assert.Equal(HttpStatusCode.OK, (await e.Candidato.PutAsJsonAsync($"{url}/respuestas",
                new GuardarRespuestaRequest(item.Id, item.Opciones[0].Id, 400))).StatusCode);

        // 4. Envío y corrección determinística: 6 ítems × 1 punto = 6.
        var envio = await EscenarioValidez.EnviarAsync(e);
        Assert.Equal(HttpStatusCode.OK, envio.StatusCode);
        Assert.Equal(EstadosEvaluacion.Corregida, (await envio.Content.ReadFromJsonAsync<EvaluacionCandidatoResumenDto>())!.Estado);
        var corregida = (await e.Reclutador.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones"))!
            .Single(x => x.Id == e.Asignada.Id);
        Assert.Equal(EstadosEvaluacion.Corregida, corregida.Estado);
        var dimension = Assert.Single(corregida.PuntajesDimension);
        Assert.Equal(("ESTILO", 6m, "Medio"), (dimension.DimensionCodigo, dimension.ValorBruto, dimension.Descriptor));

        // 5. Validez: los detectores corren y el reclutador ve las marcas.
        var validez = await e.Reclutador.GetFromJsonAsync<ValidezEvaluacionDto>($"/api/evaluaciones/{e.Asignada.Id}/validez");
        Assert.True(validez!.TieneMarcasValidez);

        // Nada de lo anterior tocó al proveedor de IA (RF-05: el motor no depende de la IA).
        Assert.Equal(0, manejador.Pedidos);

        // 6. Solo el informe se degrada: 503 con ProblemDetails y la evaluación sigue intacta.
        var informe = await e.Reclutador.PostAsync($"/api/evaluaciones/{e.Asignada.Id}/informe", null);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, informe.StatusCode);
        Assert.Equal("application/problem+json", informe.Content.Headers.ContentType?.MediaType);
        Assert.Equal(EstadosInformeIA.NoDisponible,
            (await e.Reclutador.GetFromJsonAsync<InformeIADto>($"/api/evaluaciones/{e.Asignada.Id}/informe"))!.Estado);
        var despues = (await e.Reclutador.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones"))!
            .Single(x => x.Id == e.Asignada.Id);
        Assert.Equal((EstadosEvaluacion.Corregida, corregida.PuntajeTotal), (despues.Estado, despues.PuntajeTotal));
        Assert.Equal(EstadosEvaluacion.Corregida,
            (await e.Candidato.GetFromJsonAsync<List<EvaluacionCandidatoResumenDto>>("/api/mis-evaluaciones"))!
                .Single(x => x.Id == e.Asignada.Id).Estado);
    }
}
