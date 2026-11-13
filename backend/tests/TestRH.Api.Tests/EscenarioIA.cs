using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TestRH.Application.Auth;
using TestRH.Application.IA;
using TestRH.Infrastructure.IA;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

/// <summary>
/// Auxiliares de las pruebas de IA-06 (rendimiento y modo degradado). Datos FICTICIOS; ninguna prueba de este
/// archivo sale a la red: el HTTP hacia Gemini pasa por <see cref="ManejadorProgramable"/>.
/// </summary>
internal static class EscenarioIA
{
    public const string ClaveFicticia = "clave-ficticia-de-prueba";
    public const string UrlSolicitudes = "/api/ia/solicitudes";

    /// <summary>
    /// La API con base propia y el adaptador real <c>ClienteIAGemini</c> (elegido por configuración, detrás del decorador),
    /// cuyo HTTP lo responde <paramref name="manejador"/>. Sin <paramref name="manejador"/> usa el handler real de .NET.
    /// </summary>
    public static WebApplicationFactory<Program> ConGemini(
        WebApplicationFactory<Program> factory,
        HttpMessageHandler? manejador,
        double timeoutSegundos = 5,
        string endpoint = "https://gemini.example.test/v1beta",
        Action<IServiceCollection>? servicios = null)
    {
        var baseDeDatos = $"testrh-ia06-{Guid.NewGuid()}";
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("IA:Proveedor", OpcionesIA.ProveedorGemini);
            b.UseSetting("IA:Gemini:ApiKey", ClaveFicticia);
            b.UseSetting("IA:Gemini:Endpoint", endpoint);
            b.UseSetting("IA:Gemini:Modelo", "modelo-ficticio");
            b.UseSetting("IA:TimeoutSegundos", timeoutSegundos.ToString(System.Globalization.CultureInfo.InvariantCulture));
            b.ConfigureTestServices(s =>
            {
                UsarBasePropia(s, baseDeDatos);
                if (manejador is not null)
                    s.AddHttpClient(ClienteIAGemini.NombreHttpClient).ConfigurePrimaryHttpMessageHandler(() => manejador);
                servicios?.Invoke(s);
            });
        });

        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
        return app;
    }

    public static void UsarBasePropia(IServiceCollection s, string baseDeDatos)
    {
        s.RemoveAll<DbContextOptions<AppDbContext>>();
        s.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
        s.AddDbContext<AppDbContext>(o => o
            .UseInMemoryDatabase(baseDeDatos)
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
    }

    /// <summary>El registro público no crea administradores: el token lo emite el servicio real de la app.</summary>
    public static HttpClient ClienteConRol(WebApplicationFactory<Program> app, string rol)
    {
        using var scope = app.Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<ITokenService>()
            .Emitir(new UsuarioDto(Guid.NewGuid(), $"{rol.ToLowerInvariant()}-ficticio@example.com", rol, "Usuario Ficticio"));
        var cliente = app.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return cliente;
    }

    /// <summary>Evaluación FICTICIA asignada, respondida y enviada por la API: queda Corregida.</summary>
    public static async Task<EscenarioValidez.Escenario> EvaluacionCorregidaAsync(WebApplicationFactory<Program> app)
    {
        var e = await EscenarioValidez.AsignarAsync(app.CreateClient);
        await EscenarioValidez.ResponderTodoAsync(e);
        Assert.Equal(HttpStatusCode.OK, (await EscenarioValidez.EnviarAsync(e)).StatusCode);
        return e;
    }

    public static async Task<SolicitudesIAPaginaDto> SolicitudesAsync(WebApplicationFactory<Program> app) =>
        (await ClienteConRol(app, TestRH.Domain.Roles.Administrador).GetFromJsonAsync<SolicitudesIAPaginaDto>(UrlSolicitudes))!;

    /// <summary>Cuerpo de una respuesta exitosa de generateContent con <paramref name="texto"/> como salida.</summary>
    public static HttpResponseMessage RespuestaGemini(string texto) => Json(HttpStatusCode.OK, JsonSerializer.Serialize(new
    {
        candidates = new[] { new { content = new { parts = new[] { new { text = texto } }, role = "model" }, finishReason = "STOP" } },
        modelVersion = "modelo-ficticio-001",
    }));

    /// <summary>Informe FICTICIO válido (pasa el guardarraíl) con la forma del contrato C-7.</summary>
    public const string InformeValido = """
        {"resumen":"Perfil FICTICIO con tendencias estables.","dimensiones":[{"codigo":"ESTILO","nombre":"Estilo ficticio","descripcion":"Tiende a sostener un estilo medio."}],
         "coincidencias":[],"brechas":[],"aspectosAProfundizar":[],"guiaEntrevista":["Contame una situación reciente de trabajo en equipo."]}
        """;

    public static HttpResponseMessage Json(HttpStatusCode status, string cuerpo = "{}") =>
        new(status) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") };

    /// <summary>
    /// Perfil FICTICIO y realista de una batería de tres instrumentos (personalidad laboral, competencias y razonamiento):
    /// 12 dimensiones con baremo, rango requerido y estado contra el puesto, más tres marcas de validez.
    /// </summary>
    public static PerfilCalculadoIA PerfilTresInstrumentos { get; } = new(
        Corregida: true,
        Dimensiones:
        [
            // Instrumento 1: personalidad laboral (FICTICIO)
            new("PL-RES", "Responsabilidad", 38m, 72m, "Alto", 30m, 45m, "Coincide"),
            new("PL-APE", "Apertura a la experiencia", 27m, 48m, "Medio", 25m, 40m, "Coincide"),
            new("PL-EST", "Estabilidad emocional", 21m, 31m, "Medio bajo", 26m, 45m, "Brecha"),
            new("PL-AMA", "Amabilidad", 33m, 60m, "Medio alto", 25m, 45m, "Coincide"),
            new("PL-EXT", "Extraversión", 24m, 40m, "Medio", 28m, 45m, "AProfundizar"),
            // Instrumento 2: competencias laborales (FICTICIO)
            new("CL-EQU", "Trabajo en equipo", 4.1m, 76m, "Consolidado", 3.5m, 5m, "Coincide"),
            new("CL-RES", "Orientación a resultados", 3.2m, 41m, "En desarrollo", 3.5m, 5m, "Brecha"),
            new("CL-COM", "Comunicación", 3.8m, 63m, "Consolidado", 3m, 5m, "Coincide"),
            new("CL-ADA", "Adaptabilidad", 3.4m, 52m, "En desarrollo", 3m, 5m, "AProfundizar"),
            // Instrumento 3: razonamiento (FICTICIO)
            new("RA-VER", "Razonamiento verbal", 18m, 66m, "Medio alto", 14m, 30m, "Coincide"),
            new("RA-NUM", "Razonamiento numérico", 12m, 38m, "Medio", 15m, 30m, "Brecha"),
            new("RA-ABS", "Razonamiento abstracto", 20m, 70m, "Alto", 14m, 30m, "Coincide"),
        ],
        MarcasValidez:
        [
            new("DeseabilidadSocial", false),
            new("Latencia", true),
            new("PatronMecanico", false),
        ]);

    /// <summary>C-6 fijo: cualquier evaluación devuelve el perfil indicado (para medir sin depender del motor).</summary>
    public sealed class PerfilFijo(PerfilCalculadoIA perfil) : IPerfilCalculadoLectura
    {
        public Task<PerfilCalculadoIA?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default) =>
            Task.FromResult<PerfilCalculadoIA?>(perfil);
    }
}

/// <summary>
/// HttpMessageHandler falso y programable: cada pedido lo responde el comportamiento vigente, que puede cambiarse
/// entre pasos (por ejemplo, el proveedor vuelve después de una caída). Cuenta los pedidos recibidos.
/// </summary>
internal sealed class ManejadorProgramable(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> comportamiento)
    : HttpMessageHandler
{
    private int pedidos;

    public Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Comportamiento { get; set; } = comportamiento;

    public int Pedidos => Volatile.Read(ref pedidos);

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Interlocked.Increment(ref pedidos);
        return Comportamiento(request, ct);
    }

    public static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> ConexionRechazada { get; } =
        (_, _) => throw new HttpRequestException(
            "Conexión rechazada (simulada).",
            new System.Net.Sockets.SocketException((int)System.Net.Sockets.SocketError.ConnectionRefused));

    public static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Status(HttpStatusCode status) =>
        (_, _) => Task.FromResult(EscenarioIA.Json(status, """{"error":{"message":"falla simulada"}}"""));

    /// <summary>No responde nunca: solo termina cuando el adaptador cancela por tiempo agotado.</summary>
    public static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> NoResponde { get; } =
        async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            throw new InvalidOperationException("inalcanzable");
        };

    public static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Ok(string texto) =>
        (_, _) => Task.FromResult(EscenarioIA.RespuestaGemini(texto));
}
