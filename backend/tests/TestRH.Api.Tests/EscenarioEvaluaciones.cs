using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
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

    public static HttpClient ClienteConRol(
        TestRHFactory factory,
        string rol,
        Guid? usuarioId = null,
        Guid? empresaId = null,
        Guid? reclutadorId = null,
        Guid? candidatoId = null)
    {
        using var scope = factory.Services.CreateScope();
        var tokens = scope.ServiceProvider.GetRequiredService<ITokenService>();
        var id = usuarioId ?? Guid.NewGuid();
        var token = tokens.Emitir(new UsuarioDto(
            id,
            $"{rol.ToLowerInvariant()}-{id:N}@example.com",
            rol,
            "Ficticio",
            EmpresaId: empresaId,
            ReclutadorId: reclutadorId,
            CandidatoId: candidatoId));

        var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return cliente;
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

    /// <summary>El reclutador crea un cuestionario propio y se lo asigna al candidato indicado (usuario del registro).</summary>
    public static async Task<EvaluacionResumenReclutadorDto> AsignarAsync(HttpClient reclutador, UsuarioDto candidato)
    {
        // El listado de candidatos solo muestra los que tienen una postulación visible (EVA-04): se usa el id del registro.
        var candidatoId = candidato.CandidatoId ?? throw new InvalidOperationException("El usuario no es un candidato.");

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
