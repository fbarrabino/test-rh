using System.Net;
using System.Net.Http.Json;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

/// <summary>
/// Datos FICTICIOS. Un cuestionario con umbrales de validez, asignado y respondido siempre con la primera opción
/// y latencia corta: el patrón mecánico (racha de 6 > 3) y la latencia (6 de 6 > 0,5) quedan marcados;
/// la deseabilidad (1/4 = 0,25) no.
/// </summary>
internal static class EscenarioValidez
{
    public sealed record Escenario(
        HttpClient Reclutador,
        HttpClient Candidato,
        Guid UsuarioCandidatoId,
        EvaluacionResumenReclutadorDto Asignada);

    public static GuardarInstrumentoRequest InstrumentoConUmbrales(string codigo) =>
        new(
            Codigo: codigo,
            Nombre: "Cuestionario Ficticio de Validez",
            TipoCorreccion: TiposCorreccion.SumaSimple,
            Activo: true,
            Dimensiones: [new DimensionEntradaDto("ESTILO", "Estilo ficticio", [new BaremoDto(0m, 24m, 50m, "Medio")])],
            Items: Enumerable.Range(1, 6)
                .Select(orden => new ItemEntradaDto(
                    orden,
                    $"Enunciado ficticio de validez {orden}.",
                    EsDeseabilidadSocial: orden == 1,
                    [
                        new OpcionEntradaDto(1, "Nunca", 1m),
                        new OpcionEntradaDto(2, "A veces", 2m),
                        new OpcionEntradaDto(3, "Seguido", 3m),
                        new OpcionEntradaDto(4, "Siempre", 4m),
                    ],
                    [new ClaveEntradaDto("ESTILO", 1m, false)]))
                .ToList(),
            Umbrales:
            [
                new UmbralValidezDto(TiposUmbralValidez.DeseabilidadSocial, 0.9m),
                new UmbralValidezDto(TiposUmbralValidez.LatenciaMinMs, 1000m),
                new UmbralValidezDto(TiposUmbralValidez.LatenciaPropMax, 0.5m),
                new UmbralValidezDto(TiposUmbralValidez.PatronLongitudMax, 3m),
            ]);

    /// <summary>Reclutador y candidato nuevos; el reclutador crea el cuestionario y se lo asigna.</summary>
    public static async Task<Escenario> AsignarAsync(Func<HttpClient> crearCliente)
    {
        var (reclutador, _) = await EscenarioEvaluaciones.CrearClienteAsync(crearCliente(), Roles.Reclutador);
        var (candidato, sesion) = await EscenarioEvaluaciones.CrearClienteAsync(crearCliente(), Roles.Candidato);

        var candidatos = await reclutador.GetFromJsonAsync<List<CandidatoAsignableDto>>("/api/candidatos");
        var candidatoId = candidatos!.Single(c => c.UsuarioId == sesion.Usuario.Id).Id;

        var codigo = $"VAL-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var rInst = await reclutador.PostAsJsonAsync("/api/instrumentos", InstrumentoConUmbrales(codigo));
        rInst.EnsureSuccessStatusCode();
        var inst = (await rInst.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;

        var rAsignar = await reclutador.PostAsJsonAsync("/api/evaluaciones", new AsignarEvaluacionRequest(candidatoId, InstrumentoId: inst.Id));
        Assert.Equal(HttpStatusCode.Created, rAsignar.StatusCode);
        var asignada = (await rAsignar.Content.ReadFromJsonAsync<EvaluacionResumenReclutadorDto>())!;

        return new Escenario(reclutador, candidato, sesion.Usuario.Id, asignada);
    }

    /// <summary>El candidato inicia y responde todo con la primera opción en 400 ms.</summary>
    public static async Task ResponderTodoAsync(Escenario e)
    {
        var url = $"/api/mis-evaluaciones/{e.Asignada.Id}";
        var iniciar = await e.Candidato.PostAsJsonAsync($"{url}/iniciar", new IniciarEvaluacionRequest(true, true));
        Assert.Equal(HttpStatusCode.OK, iniciar.StatusCode);
        var vista = (await iniciar.Content.ReadFromJsonAsync<EvaluacionParaRendirDto>())!;

        foreach (var item in vista.Items)
        {
            var r = await e.Candidato.PutAsJsonAsync($"{url}/respuestas", new GuardarRespuestaRequest(item.Id, item.Opciones[0].Id, 400));
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        }
    }

    public static Task<HttpResponseMessage> EnviarAsync(Escenario e) =>
        e.Candidato.PostAsync($"/api/mis-evaluaciones/{e.Asignada.Id}/enviar", null);
}
