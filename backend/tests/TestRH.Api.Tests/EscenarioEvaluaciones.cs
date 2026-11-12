using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TestRH.Application.Auth;
using TestRH.Application.Psicometria;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

/// <summary>Arma usuarios, un cuestionario ficticio y asignaciones a través de la API.</summary>
internal static class EscenarioEvaluaciones
{
    public const string Password = "Prueba123";

    public static async Task<(HttpClient Cliente, AuthResponse Sesion)> CrearClienteAsync(HttpClient c, string rol)
    {
        var email = $"{rol.ToLowerInvariant()}-{Guid.NewGuid():N}@example.com";
        var resp = await c.PostAsJsonAsync("/api/auth/registro",
            new RegistroRequest("Ficticia", "Prueba", email, Password, true, rol));
        resp.EnsureSuccessStatusCode();
        var sesion = (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.Token);
        return (c, sesion);
    }

    public static GuardarInstrumentoRequest InstrumentoFicticio(string codigo) =>
        new(
            Codigo: codigo,
            Nombre: "Cuestionario Ficticio de Aislamiento",
            TipoCorreccion: TiposCorreccion.SumaSimple,
            Activo: true,
            Dimensiones:
            [
                new DimensionEntradaDto("ORDEN", "Orden ficticio", [new BaremoDto(1m, 4m, 50m, "Medio")]),
            ],
            Items:
            [
                new ItemEntradaDto(1, "Enunciado ficticio uno.", false, [
                    new OpcionEntradaDto(1, "Rara vez", 1m),
                    new OpcionEntradaDto(2, "Frecuentemente", 2m),
                ], [new ClaveEntradaDto("ORDEN", 1m, false)]),
                new ItemEntradaDto(2, "Enunciado ficticio dos.", false, [
                    new OpcionEntradaDto(1, "Rara vez", 1m),
                    new OpcionEntradaDto(2, "Frecuentemente", 2m),
                ], [new ClaveEntradaDto("ORDEN", 1m, false)]),
            ]);

    /// <summary>El reclutador crea un cuestionario propio y se lo asigna al candidato del usuario indicado.</summary>
    public static async Task<EvaluacionResumenReclutadorDto> AsignarAsync(HttpClient reclutador, Guid usuarioCandidatoId)
    {
        var candidatos = await reclutador.GetFromJsonAsync<List<CandidatoAsignableDto>>("/api/candidatos");
        var candidatoId = candidatos!.Single(c => c.UsuarioId == usuarioCandidatoId).Id;

        var codigo = $"AIS-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var rInst = await reclutador.PostAsJsonAsync("/api/instrumentos", InstrumentoFicticio(codigo));
        rInst.EnsureSuccessStatusCode();
        var inst = (await rInst.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;

        var rAsignar = await reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(candidatoId, InstrumentoId: inst.Id));
        Assert.Equal(HttpStatusCode.Created, rAsignar.StatusCode);
        return (await rAsignar.Content.ReadFromJsonAsync<EvaluacionResumenReclutadorDto>())!;
    }
}
