using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TestRH.Application.Auditoria;
using TestRH.Application.IA;
using TestRH.Infrastructure.IA;

namespace TestRH.Api.Tests;

// Datos ficticios. Ningún test llama a la red: el HTTP pasa por ManejadorFalso.
public class AdaptadoresIATests
{
    private const string Clave = "clave-ficticia-de-prueba";

    private static readonly SolicitudAnonimaIA Solicitud = new(
        TipoSalidaIA.InformePerfil,
        "Describí cada dimensión.",
        [new DimensionAnonimaIA("D1", "Organización", 4, 70, "Consolidado", 3, 5, "Coincide"),
         new DimensionAnonimaIA("D2", "Comunicación", 2, 30, "Inicial", 3, 5, "Brecha")],
        []);

    private static OpcionesIA Opciones(double timeoutSegundos = 5) => new()
    {
        Proveedor = "Gemini",
        TimeoutSegundos = timeoutSegundos,
        Gemini = new() { Endpoint = "https://gemini.example.test/v1beta", Modelo = "modelo-ficticio", ApiKey = Clave },
    };

    private static ClienteIAGemini Gemini(ManejadorFalso manejador, double timeoutSegundos = 5) =>
        new(new FabricaHttp(manejador), Options.Create(Opciones(timeoutSegundos)));

    private static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Responder(
        HttpStatusCode status, string cuerpo = "{}") =>
        (_, _) => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") });

    private static string RespuestaGemini(string texto) => JsonSerializer.Serialize(new
    {
        candidates = new[] { new { content = new { parts = new[] { new { text = texto } }, role = "model" }, finishReason = "STOP" } },
        modelVersion = "modelo-ficticio-001",
    });

    [Fact]
    public async Task Gemini_manda_la_clave_en_el_encabezado_y_devuelve_texto_y_version_del_modelo()
    {
        var manejador = new ManejadorFalso(Responder(HttpStatusCode.OK, RespuestaGemini("""{"resumen":"FICTICIO"}""")));

        var respuesta = await Gemini(manejador).GenerarAsync(Solicitud);

        Assert.Equal(("""{"resumen":"FICTICIO"}""", "modelo-ficticio-001"), (respuesta.Texto, respuesta.ModeloVersion));
        var (pedido, cuerpo) = Assert.Single(manejador.Pedidos);
        Assert.Equal("https://gemini.example.test/v1beta/models/modelo-ficticio:generateContent", pedido.RequestUri!.ToString());
        Assert.Equal(Clave, Assert.Single(pedido.Headers.GetValues("x-goog-api-key")));
        Assert.DoesNotContain(Clave, pedido.RequestUri.ToString());

        using var json = JsonDocument.Parse(cuerpo);
        Assert.Equal("Describí cada dimensión.", json.RootElement.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());
        var config = json.RootElement.GetProperty("generationConfig");
        Assert.Equal("application/json", config.GetProperty("responseMimeType").GetString());
        Assert.Equal(JsonValueKind.Object, config.GetProperty("responseSchema").ValueKind);
        Assert.Contains("Organización", json.RootElement.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString());
    }

    [Fact]
    public async Task Gemini_reintenta_una_vez_ante_un_5xx_y_devuelve_la_segunda_respuesta()
    {
        var manejador = new ManejadorFalso(
            Responder(HttpStatusCode.ServiceUnavailable),
            Responder(HttpStatusCode.OK, RespuestaGemini("{}")));

        var respuesta = await Gemini(manejador).GenerarAsync(Solicitud);

        Assert.Equal("{}", respuesta.Texto);
        Assert.Equal(2, manejador.Pedidos.Count);
    }

    [Fact]
    public async Task Gemini_con_dos_5xx_seguidos_queda_proveedor_no_disponible()
    {
        var manejador = new ManejadorFalso(Responder(HttpStatusCode.InternalServerError));

        var error = await Assert.ThrowsAsync<FalloProveedorIAException>(() => Gemini(manejador).GenerarAsync(Solicitud));

        Assert.Equal(ResultadosSolicitudIA.ProveedorNoDisponible, error.Resultado);
        Assert.Equal(2, manejador.Pedidos.Count);
    }

    [Fact]
    public async Task Gemini_con_conexion_rechazada_reintenta_una_vez_y_queda_proveedor_no_disponible()
    {
        var manejador = new ManejadorFalso((_, _) => throw new HttpRequestException("conexión rechazada"));

        var error = await Assert.ThrowsAsync<FalloProveedorIAException>(() => Gemini(manejador).GenerarAsync(Solicitud));

        Assert.Equal(ResultadosSolicitudIA.ProveedorNoDisponible, error.Resultado);
        Assert.Equal(2, manejador.Pedidos.Count);
    }

    [Fact]
    public async Task Gemini_con_cuota_agotada_no_reintenta_y_queda_proveedor_no_disponible()
    {
        var manejador = new ManejadorFalso(Responder(HttpStatusCode.TooManyRequests));

        var error = await Assert.ThrowsAsync<FalloProveedorIAException>(() => Gemini(manejador).GenerarAsync(Solicitud));

        Assert.Equal(ResultadosSolicitudIA.ProveedorNoDisponible, error.Resultado);
        Assert.Single(manejador.Pedidos);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task Gemini_con_un_4xx_no_reintenta_y_queda_error_sin_exponer_la_clave(HttpStatusCode status)
    {
        var manejador = new ManejadorFalso(Responder(status, $$$"""{"error":{"message":"API key {{{Clave}}} inválida"}}"""));

        var error = await Assert.ThrowsAsync<FalloProveedorIAException>(() => Gemini(manejador).GenerarAsync(Solicitud));

        Assert.Equal(ResultadosSolicitudIA.Error, error.Resultado);
        Assert.Single(manejador.Pedidos);
        Assert.DoesNotContain(Clave, error.Message);
    }

    [Theory]
    [InlineData("no es json")]
    [InlineData("""{"candidates":[]}""")]
    [InlineData("""{"candidates":[{"finishReason":"SAFETY"}]}""")]
    public async Task Gemini_con_una_respuesta_sin_texto_queda_error(string cuerpo)
    {
        var manejador = new ManejadorFalso(Responder(HttpStatusCode.OK, cuerpo));

        var error = await Assert.ThrowsAsync<FalloProveedorIAException>(() => Gemini(manejador).GenerarAsync(Solicitud));

        Assert.Equal(ResultadosSolicitudIA.Error, error.Resultado);
    }

    [Fact]
    public async Task Gemini_que_tarda_mas_que_el_limite_queda_timeout()
    {
        var manejador = new ManejadorFalso(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var error = await Assert.ThrowsAsync<FalloProveedorIAException>(() => Gemini(manejador, timeoutSegundos: 0.2).GenerarAsync(Solicitud));

        Assert.Equal(ResultadosSolicitudIA.Timeout, error.Resultado);
    }

    [Fact]
    public async Task Fake_devuelve_siempre_el_mismo_JSON_con_una_descripcion_por_dimension()
    {
        var fake = new ClienteIAFake();

        var primera = await fake.GenerarAsync(Solicitud);
        var segunda = await fake.GenerarAsync(Solicitud);

        Assert.Equal(primera, segunda);
        Assert.Equal(ClienteIAFake.ModeloVersion, primera.ModeloVersion);
        using var json = JsonDocument.Parse(primera.Texto);
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("resumen").GetString()));
        Assert.Equal(["D1", "D2"], json.RootElement.GetProperty("dimensiones").EnumerateArray().Select(d => d.GetProperty("codigo").GetString()));
        Assert.Equal(1, json.RootElement.GetProperty("coincidencias").GetArrayLength());
        Assert.Equal(1, json.RootElement.GetProperty("brechas").GetArrayLength());
        Assert.NotEqual(0, json.RootElement.GetProperty("guiaEntrevista").GetArrayLength());
    }

    [Theory]
    [InlineData("Fake", Clave, ClienteIAFake.ModeloVersion)]
    [InlineData("Gemini", "", ClienteIAFake.ModeloVersion)] // sin clave arranca con el Fake (ADR 0007)
    [InlineData("Gemini", Clave, "modelo-ficticio-001")]
    public async Task La_configuracion_elige_el_adaptador_sin_tocar_codigo(string proveedor, string clave, string versionEsperada)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IA:Proveedor"] = proveedor,
            ["IA:Gemini:Endpoint"] = "https://gemini.example.test/v1beta",
            ["IA:Gemini:ApiKey"] = clave,
        }).Build();
        var manejador = new ManejadorFalso(Responder(HttpStatusCode.OK, RespuestaGemini("{}")));
        var servicios = new ServiceCollection()
            .AddLogging()
            .AddScoped<IAuditoriaRegistro, AuditoriaNula>()
            .AgregarIA(config);
        servicios.AddHttpClient(ClienteIAGemini.NombreHttpClient).ConfigurePrimaryHttpMessageHandler(() => manejador);

        using var proveedorDeServicios = servicios.BuildServiceProvider();
        using var scope = proveedorDeServicios.CreateScope();
        var cliente = scope.ServiceProvider.GetRequiredService<IClienteIA>();
        var respuesta = await cliente.GenerarAsync(Solicitud);

        Assert.IsType<ClienteIAAnonimizador>(cliente);
        Assert.Equal(versionEsperada, respuesta.ModeloVersion);
    }

    [Fact]
    public void Un_proveedor_desconocido_falla_al_arrancar()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["IA:Proveedor"] = "Otro" }).Build();

        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AgregarIA(config));
    }

    private sealed class ManejadorFalso(params Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>>[] respuestas)
        : HttpMessageHandler
    {
        public List<(HttpRequestMessage Pedido, string Cuerpo)> Pedidos { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Pedidos.Add((request, request.Content is null ? "" : await request.Content.ReadAsStringAsync(ct)));
            return await respuestas[Math.Min(Pedidos.Count, respuestas.Length) - 1](request, ct);
        }
    }

    private sealed class FabricaHttp(HttpMessageHandler manejador) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(manejador, disposeHandler: false);
    }

    private sealed class AuditoriaNula : IAuditoriaRegistro
    {
        public Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default) =>
            Task.CompletedTask;
    }
}
