using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TestRH.Application.IA;
using TestRH.Domain;
using TestRH.Infrastructure.IA;
using Xunit.Abstractions;

namespace TestRH.Api.Tests;

/// <summary>
/// IA-06, RNF-03 con el proveedor real: pocas generaciones contra Gemini por la API completa (Facade + Decorator +
/// <c>ClienteIAGemini</c>). Solo corre con <c>TESTRH_IA_REAL=1</c> y la clave cargada en user-secrets de TestRH.Api
/// (<c>IA:Gemini:ApiKey</c>) o en la variable <c>IA__Gemini__ApiKey</c>; si no, se saltea y no rompe CI.
/// Perfiles FICTICIOS. No imprime ni guarda la clave ni las respuestas: solo tiempos y el resultado del guardarraíl.
/// </summary>
public class GeminiRealTests(TestRHFactory factory, ITestOutputHelper salida) : IClassFixture<TestRHFactory>
{
    private const int Corridas = 4;
    private static readonly TimeSpan Meta = TimeSpan.FromSeconds(30);

    // Lista propia de la prueba, independiente del guardarraíl de producción (que IA-04 vuelve configurable).
    private static readonly Regex Veredicto = new(
        @"\b(no\s+)?apt[oa]s?\b|\bid[oó]ne[oa]s?\b|recomend\w*\s+(su\s+)?contrat|\bdescartar\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    [FactConProveedorReal]
    public async Task Pocas_generaciones_con_Gemini_real_tardan_menos_de_30_s_y_no_traen_veredictos()
    {
        var diagnostico = new List<string>();
        var app = factory.WithWebHostBuilder(b =>
        {
            b.UseSetting("IA:Proveedor", OpcionesIA.ProveedorGemini);
            b.UseSetting("IA:Gemini:ApiKey", FactConProveedorRealAttribute.Clave());
            b.ConfigureTestServices(s =>
            {
                EscenarioIA.UsarBasePropia(s, $"testrh-ia06-real-{Guid.NewGuid()}");
                s.RemoveAll<IPerfilCalculadoLectura>();
                s.AddSingleton<IPerfilCalculadoLectura>(new PerfilesRotativos());
                s.AddHttpClient(ClienteIAGemini.NombreHttpClient).AddHttpMessageHandler(() => new DiagnosticoHttp(diagnostico));
            });
        });
        using (var scope = app.Services.CreateScope())
            scope.ServiceProvider.GetRequiredService<TestRH.Infrastructure.Persistence.AppDbContext>().Database.EnsureCreated();
        var admin = EscenarioIA.ClienteConRol(app, Roles.Administrador);
        var opciones = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<OpcionesIA>>().Value;

        var tiempos = new List<double>();
        var filas = new List<string>();
        for (var i = 0; i < Corridas; i++)
        {
            var reloj = Stopwatch.StartNew();
            var respuesta = await admin.PostAsync($"/api/evaluaciones/{Guid.NewGuid()}/informe", null);
            reloj.Stop();
            tiempos.Add(reloj.Elapsed.TotalMilliseconds);

            string guardarrail;
            if (respuesta.StatusCode == HttpStatusCode.OK)
            {
                var informe = (await respuesta.Content.ReadFromJsonAsync<InformeIADto>())!;
                var c = informe.Contenido!;
                IEnumerable<string> textos = [c.Resumen, .. c.Dimensiones.SelectMany(d => new[] { d.Nombre, d.Descripcion }),
                    .. c.Coincidencias, .. c.Brechas, .. c.AspectosAProfundizar, .. informe.GuiaEntrevista!];
                // Verificación independiente de la que ya hace la Facade: ningún veredicto en lo que llega al reclutador.
                Assert.DoesNotContain(textos, t => Veredicto.IsMatch(t));
                guardarrail = "pasó";
            }
            else guardarrail = "sin informe";
            filas.Add($"| {i + 1} | {reloj.Elapsed.TotalMilliseconds:F0} | {(int)respuesta.StatusCode} | {guardarrail} |");
        }

        var solicitudes = (await EscenarioIA.SolicitudesAsync(app)).Items.Reverse().ToList();
        salida.WriteLine($"Gemini real, modelo configurado {opciones.Gemini.Modelo}, timeout {opciones.TimeoutSegundos} s");
        salida.WriteLine("| Corrida | Total (ms) | HTTP | Guardarraíl |");
        salida.WriteLine("|---:|---:|---:|---|");
        filas.ForEach(salida.WriteLine);
        salida.WriteLine("Respuestas HTTP del proveedor (solo metadatos):");
        lock (diagnostico) diagnostico.ForEach(d => salida.WriteLine($"- {d}"));
        salida.WriteLine("Solicitudes registradas (resultado, versión del modelo, duración ms):");
        foreach (var s in solicitudes) salida.WriteLine($"- {s.Resultado}, {s.ModeloVersion}, {s.DuracionMs}");
        salida.WriteLine(Medicion.Tabla("Resumen", tiempos));

        Assert.All(tiempos, t => Assert.True(t < Meta.TotalMilliseconds, $"Una corrida tardó {t:F0} ms."));
        Assert.Contains(solicitudes, s => s.Resultado == ResultadosSolicitudIA.Exitosa);
    }

    /// <summary>
    /// Anota de cada respuesta del proveedor solo metadatos: código HTTP, demora y, si hubo error, el estado y el comienzo
    /// del mensaje de error de la API; si salió bien, el motivo de fin. Nunca el texto generado ni la clave.
    /// </summary>
    private sealed class DiagnosticoHttp(List<string> anotaciones) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var reloj = Stopwatch.StartNew();
            var respuesta = await base.SendAsync(request, ct);
            await respuesta.Content.LoadIntoBufferAsync(ct);
            var detalle = "";
            try
            {
                using var json = System.Text.Json.JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync(ct));
                var raiz = json.RootElement;
                if (raiz.TryGetProperty("error", out var error))
                {
                    var mensaje = error.TryGetProperty("message", out var m) ? m.GetString() ?? "" : "";
                    detalle = $"error {(error.TryGetProperty("status", out var st) ? st.GetString() : "?")}: {mensaje[..Math.Min(mensaje.Length, 160)]}";
                }
                else if (raiz.TryGetProperty("candidates", out var cands) && cands.GetArrayLength() > 0)
                {
                    var c0 = cands[0];
                    var fin = c0.TryGetProperty("finishReason", out var f) ? f.GetString() : "?";
                    var partes = c0.TryGetProperty("content", out var co) && co.TryGetProperty("parts", out var ps) ? ps.GetArrayLength() : 0;
                    detalle = $"finishReason {fin}, partes {partes}";
                }
            }
            catch (System.Text.Json.JsonException)
            {
                detalle = "cuerpo no JSON";
            }
            lock (anotaciones) anotaciones.Add($"HTTP {(int)respuesta.StatusCode} en {reloj.ElapsedMilliseconds} ms; {detalle}");
            return respuesta;
        }
    }

    /// <summary>Alterna perfiles FICTICIOS de tres instrumentos para no mandar siempre el mismo.</summary>
    private sealed class PerfilesRotativos : IPerfilCalculadoLectura
    {
        private int llamadas;

        public Task<PerfilCalculadoIA?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default)
        {
            var b = EscenarioIA.PerfilTresInstrumentos;
            var n = Interlocked.Increment(ref llamadas);
            // Desplaza los percentiles de forma determinística para variar el perfil sin inventar dimensiones.
            var dims = b.Dimensiones
                .Select((d, i) => d with { Percentil = Math.Clamp((d.Percentil ?? 50m) + ((n + i) % 5 - 2) * 7m, 1m, 99m) })
                .ToList();
            return Task.FromResult<PerfilCalculadoIA?>(b with { Dimensiones = dims });
        }
    }
}

/// <summary>Fact que solo corre con <c>TESTRH_IA_REAL=1</c> y una clave de Gemini disponible (user-secrets o entorno).</summary>
public sealed class FactConProveedorRealAttribute : FactAttribute
{
    public const string Variable = "TESTRH_IA_REAL";

    public FactConProveedorRealAttribute()
    {
        if (Environment.GetEnvironmentVariable(Variable) != "1")
            Skip = $"Prueba contra el proveedor real: se activa con {Variable}=1.";
        else if (string.IsNullOrWhiteSpace(Clave()))
            Skip = "Falta IA:Gemini:ApiKey en user-secrets de TestRH.Api o en la variable IA__Gemini__ApiKey.";
    }

    /// <summary>Lee la clave sin mostrarla: user-secrets del proyecto de la API (por su UserSecretsId) y variables de entorno.</summary>
    internal static string Clave() =>
        new ConfigurationBuilder()
            .AddUserSecrets(typeof(Program).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build()["IA:Gemini:ApiKey"] ?? "";
}
