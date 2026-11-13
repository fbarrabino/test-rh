using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.IA;
using TestRH.Application.Psicometria;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

/// <summary>
/// IA-06, RNF-04: modo degradado ante la caída del proveedor, a nivel API y con el adaptador real <c>ClienteIAGemini</c>
/// (detrás del decorador). El HTTP lo responde un handler falso: sin red, repetible. Datos FICTICIOS.
/// Clasificación esperada (ADR 0007, punto 6): sin conexión, 5xx o 429 → ProveedorNoDisponible; tiempo agotado → Timeout.
/// </summary>
public class ModoDegradadoIATests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    public static TheoryData<string, string, int> Escenarios => new()
    {
        // escenario, resultado esperado en SolicitudIA, pedidos esperados al proveedor (5xx y conexión rechazada se reintentan una vez)
        { "conexion-rechazada", ResultadosSolicitudIA.ProveedorNoDisponible, 2 },
        { "tiempo-agotado", ResultadosSolicitudIA.Timeout, 1 },
        { "error-500", ResultadosSolicitudIA.ProveedorNoDisponible, 2 },
        { "error-503", ResultadosSolicitudIA.ProveedorNoDisponible, 2 },
        { "cuota-429", ResultadosSolicitudIA.ProveedorNoDisponible, 1 },
    };

    private static Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> Falla(string escenario) => escenario switch
    {
        "conexion-rechazada" => ManejadorProgramable.ConexionRechazada,
        "tiempo-agotado" => ManejadorProgramable.NoResponde,
        "error-500" => ManejadorProgramable.Status(HttpStatusCode.InternalServerError),
        "error-503" => ManejadorProgramable.Status(HttpStatusCode.ServiceUnavailable),
        "cuota-429" => ManejadorProgramable.Status(HttpStatusCode.TooManyRequests),
        _ => throw new ArgumentOutOfRangeException(nameof(escenario)),
    };

    [Theory]
    [MemberData(nameof(Escenarios))]
    public async Task Con_el_proveedor_caido_no_hay_informe_queda_la_solicitud_y_la_API_responde_503_con_ProblemDetails(
        string escenario, string resultadoEsperado, int pedidosEsperados)
    {
        var manejador = new ManejadorProgramable(Falla(escenario));
        var app = EscenarioIA.ConGemini(factory, manejador, timeoutSegundos: 0.5);
        var e = await EscenarioIA.EvaluacionCorregidaAsync(app);
        var url = $"/api/evaluaciones/{e.Asignada.Id}/informe";

        var generar = await e.Reclutador.PostAsync(url, null);

        // La API responde sin excepción no controlada: 503 con ProblemDetails claro, que invita a reintentar.
        Assert.Equal(HttpStatusCode.ServiceUnavailable, generar.StatusCode);
        Assert.Equal("application/problem+json", generar.Content.Headers.ContentType?.MediaType);
        var problema = (await generar.Content.ReadFromJsonAsync<ProblemDetails>())!;
        Assert.Equal(503, problema.Status);
        Assert.Contains("no está disponible", problema.Detail);
        Assert.Contains("probá de nuevo", problema.Detail);
        Assert.Contains("puntajes no se ven afectados", problema.Detail);
        Assert.Equal(pedidosEsperados, manejador.Pedidos);

        // No se generó informe: el GET devuelve NoDisponible, sin contenido.
        var informe = await e.Reclutador.GetFromJsonAsync<InformeIADto>(url);
        Assert.Equal(EstadosInformeIA.NoDisponible, informe!.Estado);
        Assert.Null(informe.Contenido);
        Assert.Null(informe.GuiaEntrevista);

        // SolicitudIA registra una sola fila (una generación) con el resultado clasificado y sin versión de modelo.
        var fila = Assert.Single((await EscenarioIA.SolicitudesAsync(app)).Items);
        Assert.Equal((e.Asignada.Id, resultadoEsperado, "sin-respuesta"), (fila.EvaluacionId, fila.Resultado, fila.ModeloVersion));

        // El resto del sistema sigue igual: la evaluación sigue corregida y con sus puntajes.
        var evaluacion = (await e.Reclutador.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones"))!
            .Single(x => x.Id == e.Asignada.Id);
        Assert.Equal(EstadosEvaluacion.Corregida, evaluacion.Estado);
        Assert.NotEmpty(evaluacion.PuntajesDimension);
    }

    [Theory]
    [MemberData(nameof(Escenarios))]
    public async Task Cuando_el_proveedor_vuelve_el_reintento_genera_el_informe(string escenario, string resultadoEsperado, int _)
    {
        var manejador = new ManejadorProgramable(Falla(escenario));
        var app = EscenarioIA.ConGemini(factory, manejador, timeoutSegundos: 0.5);
        var e = await EscenarioIA.EvaluacionCorregidaAsync(app);
        var url = $"/api/evaluaciones/{e.Asignada.Id}/informe";
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await e.Reclutador.PostAsync(url, null)).StatusCode);

        manejador.Comportamiento = ManejadorProgramable.Ok(EscenarioIA.InformeValido);
        var reintento = await e.Reclutador.PostAsync(url, null);

        Assert.Equal(HttpStatusCode.OK, reintento.StatusCode);
        var informe = (await reintento.Content.ReadFromJsonAsync<InformeIADto>())!;
        Assert.Equal((EstadosInformeIA.Generado, "modelo-ficticio-001"), (informe.Estado, informe.ModeloVersion));
        Assert.Equal(EstadosInformeIA.Generado, (await e.Reclutador.GetFromJsonAsync<InformeIADto>(url))!.Estado);
        var solicitudes = (await EscenarioIA.SolicitudesAsync(app)).Items;
        Assert.Equal([ResultadosSolicitudIA.Exitosa, resultadoEsperado], solicitudes.Select(s => s.Resultado)); // más reciente primero
    }

    [Fact]
    public async Task Un_informe_ya_generado_se_sigue_mostrando_si_un_intento_posterior_falla()
    {
        var manejador = new ManejadorProgramable(ManejadorProgramable.Ok(EscenarioIA.InformeValido));
        var app = EscenarioIA.ConGemini(factory, manejador);
        var e = await EscenarioIA.EvaluacionCorregidaAsync(app);
        var url = $"/api/evaluaciones/{e.Asignada.Id}/informe";
        Assert.Equal(HttpStatusCode.OK, (await e.Reclutador.PostAsync(url, null)).StatusCode);

        manejador.Comportamiento = ManejadorProgramable.Status(HttpStatusCode.TooManyRequests);
        var fallido = await e.Reclutador.PostAsync(url, null);
        var consultado = await e.Reclutador.GetFromJsonAsync<InformeIADto>(url);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, fallido.StatusCode);
        Assert.Equal(EstadosInformeIA.Generado, consultado!.Estado);
        Assert.NotNull(consultado.Contenido);
    }

    /// <summary>
    /// Conexión rechazada de verdad (sin handler falso): un puerto local que nadie escucha. No sale a internet;
    /// verifica que el handler real de .NET también termina en ProveedorNoDisponible y en 503.
    /// </summary>
    [Fact]
    public async Task Con_un_puerto_local_cerrado_la_conexion_rechazada_real_tambien_queda_proveedor_no_disponible()
    {
        var app = EscenarioIA.ConGemini(factory, manejador: null, timeoutSegundos: 10, endpoint: $"http://127.0.0.1:{PuertoLibre()}/v1beta");
        var e = await EscenarioIA.EvaluacionCorregidaAsync(app);

        var generar = await e.Reclutador.PostAsync($"/api/evaluaciones/{e.Asignada.Id}/informe", null);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, generar.StatusCode);
        Assert.Equal("application/problem+json", generar.Content.Headers.ContentType?.MediaType);
        Assert.Equal(ResultadosSolicitudIA.ProveedorNoDisponible, Assert.Single((await EscenarioIA.SolicitudesAsync(app)).Items).Resultado);
    }

    private static int PuertoLibre()
    {
        var escucha = new TcpListener(IPAddress.Loopback, 0);
        escucha.Start();
        var puerto = ((IPEndPoint)escucha.LocalEndpoint).Port;
        escucha.Stop();
        return puerto;
    }
}
