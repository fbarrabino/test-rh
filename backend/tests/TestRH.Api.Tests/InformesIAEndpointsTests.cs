using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TestRH.Application.Auth;
using TestRH.Application.IA;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

// Datos ficticios. La API de tests usa el adaptador Fake: no hay red ni clave.
public class InformesIAEndpointsTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    private async Task<(HttpClient Cliente, AuthResponse Sesion)> ClienteConRolAsync(string rol)
    {
        var c = factory.CreateClient();
        var resp = await c.PostAsJsonAsync("/api/auth/registro",
            new RegistroRequest("Ficticia", "Prueba", $"{rol.ToLowerInvariant()}-{Guid.NewGuid():N}@example.com", "Prueba123", true, rol));
        resp.EnsureSuccessStatusCode();
        var sesion = (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.Token);
        return (c, sesion);
    }

    /// <summary>Un reclutador asigna un cuestionario FICTICIO de una dimensión; con <paramref name="rendir"/> el candidato lo completa.</summary>
    private async Task<(HttpClient Reclutador, HttpClient Candidato, Guid EvaluacionId)> EvaluacionAsync(bool rendir)
    {
        var (reclutador, _) = await ClienteConRolAsync(Roles.Reclutador);
        var (candidato, sesion) = await ClienteConRolAsync(Roles.Candidato);
        var candidatos = await reclutador.GetFromJsonAsync<List<CandidatoAsignableDto>>("/api/candidatos");
        var candidatoId = candidatos!.Single(c => c.UsuarioId == sesion.Usuario.Id).Id;

        var codigo = $"IA-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var instrumento = await (await reclutador.PostAsJsonAsync("/api/instrumentos", new GuardarInstrumentoRequest(
            codigo, "Cuestionario Ficticio", TiposCorreccion.SumaSimple, true,
            [new DimensionEntradaDto("ORG", "Organización", [new BaremoDto(0m, 1m, 30m, "Inicial"), new BaremoDto(2m, 9m, 80m, "Consolidado")])],
            [new ItemEntradaDto(1, "Planifico mis entregas.", false,
                [new OpcionEntradaDto(1, "Rara vez", 1m), new OpcionEntradaDto(2, "Frecuentemente", 2m)],
                [new ClaveEntradaDto("ORG", 1m, false)])])))
            .Content.ReadFromJsonAsync<InstrumentoDetalleDto>();
        var asignada = await (await reclutador.PostAsJsonAsync("/api/evaluaciones", new AsignarEvaluacionRequest(candidatoId, InstrumentoId: instrumento!.Id)))
            .Content.ReadFromJsonAsync<EvaluacionResumenReclutadorDto>();

        if (rendir)
        {
            var paraRendir = await (await candidato.PostAsJsonAsync($"/api/mis-evaluaciones/{asignada!.Id}/iniciar", new IniciarEvaluacionRequest(true, true)))
                .Content.ReadFromJsonAsync<EvaluacionParaRendirDto>();
            var item = paraRendir!.Items[0];
            (await candidato.PutAsJsonAsync($"/api/mis-evaluaciones/{asignada.Id}/respuestas", new GuardarRespuestaRequest(item.Id, item.Opciones[1].Id, 1200)))
                .EnsureSuccessStatusCode();
            (await candidato.PostAsync($"/api/mis-evaluaciones/{asignada.Id}/enviar", null)).EnsureSuccessStatusCode();
        }

        return (reclutador, candidato, asignada!.Id);
    }

    [Fact]
    public async Task El_reclutador_genera_el_informe_de_una_evaluacion_corregida_y_despues_lo_consulta()
    {
        var (reclutador, _, evaluacionId) = await EvaluacionAsync(rendir: true);

        var antes = await reclutador.GetFromJsonAsync<InformeIADto>($"/api/evaluaciones/{evaluacionId}/informe");
        var generar = await reclutador.PostAsync($"/api/evaluaciones/{evaluacionId}/informe", null);
        var despues = await reclutador.GetFromJsonAsync<InformeIADto>($"/api/evaluaciones/{evaluacionId}/informe");

        Assert.Equal(EstadosInformeIA.Pendiente, antes!.Estado);
        Assert.Equal(HttpStatusCode.OK, generar.StatusCode);
        var informe = (await generar.Content.ReadFromJsonAsync<InformeIADto>())!;
        Assert.Equal(EstadosInformeIA.Generado, informe.Estado);
        Assert.Equal("fake-determinista-1", informe.ModeloVersion);
        var dimension = Assert.Single(informe.Contenido!.Dimensiones);
        Assert.Equal(("ORG", "Organización"), (dimension.Codigo, dimension.Nombre));
        Assert.Contains("Consolidado", dimension.Descripcion);
        Assert.NotEmpty(informe.GuiaEntrevista!);
        Assert.Equal(EstadosInformeIA.Generado, despues!.Estado);
    }

    [Fact]
    public async Task Una_evaluacion_sin_corregir_devuelve_409()
    {
        var (reclutador, _, evaluacionId) = await EvaluacionAsync(rendir: false);

        var respuesta = await reclutador.PostAsync($"/api/evaluaciones/{evaluacionId}/informe", null);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task Otro_reclutador_recibe_404_y_el_candidato_403()
    {
        var (_, candidato, evaluacionId) = await EvaluacionAsync(rendir: true);
        var (otroReclutador, _) = await ClienteConRolAsync(Roles.Reclutador);

        Assert.Equal(HttpStatusCode.NotFound, (await otroReclutador.PostAsync($"/api/evaluaciones/{evaluacionId}/informe", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await otroReclutador.GetAsync($"/api/evaluaciones/{evaluacionId}/informe")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await candidato.GetAsync($"/api/evaluaciones/{evaluacionId}/informe")).StatusCode);
    }

    [Fact]
    public async Task Una_evaluacion_inexistente_devuelve_404()
    {
        var (reclutador, _) = await ClienteConRolAsync(Roles.Reclutador);

        var respuesta = await reclutador.PostAsync($"/api/evaluaciones/{Guid.NewGuid()}/informe", null);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }
}
