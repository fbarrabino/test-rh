using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TestRH.Application.Auditoria;
using TestRH.Application.IA;
using TestRH.Domain;
using TestRH.Infrastructure.IA;
using Xunit.Abstractions;

namespace TestRH.Api.Tests;

/// <summary>
/// IA-06, RNF-03: el informe con IA se genera en menos de 30 s. 20 generaciones por la API completa
/// (controlador → Facade → Decorator de anonimización → adaptador Fake con latencia simulada → guardarraíl →
/// persistencia de InformeIA y SolicitudIA) con un perfil FICTICIO de tres instrumentos. El máximo es una aserción.
/// </summary>
public class RendimientoIATests(TestRHFactory factory, ITestOutputHelper salida) : IClassFixture<TestRHFactory>
{
    private const int Corridas = 20;
    private const int Semilla = 20261112;
    private const int LatenciaMinimaMs = 50;
    private const int LatenciaMaximaMs = 300;
    private static readonly TimeSpan Meta = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Veinte_informes_con_el_adaptador_Fake_y_latencia_simulada_se_generan_en_menos_de_30_s()
    {
        var azar = new Random(Semilla);
        var latencias = new List<double>(); // demora simulada efectivamente transcurrida en cada llamada al proveedor
        int Sortear()
        {
            lock (azar) return azar.Next(LatenciaMinimaMs, LatenciaMaximaMs + 1);
        }
        void Registrar(double ms)
        {
            lock (latencias) latencias.Add(ms);
        }

        var app = AppConFakeLento(Sortear, Registrar);
        var admin = EscenarioIA.ClienteConRol(app, Roles.Administrador);
        var tiempos = new List<double>();

        for (var i = 0; i < Corridas; i++)
        {
            var evaluacionId = Guid.NewGuid();
            var reloj = Stopwatch.StartNew();
            var respuesta = await admin.PostAsync($"/api/evaluaciones/{evaluacionId}/informe", null);
            reloj.Stop();

            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
            var informe = (await respuesta.Content.ReadFromJsonAsync<InformeIADto>())!;
            Assert.Equal(EstadosInformeIA.Generado, informe.Estado);
            Assert.Equal(EscenarioIA.PerfilTresInstrumentos.Dimensiones.Count, informe.Contenido!.Dimensiones.Count);
            tiempos.Add(reloj.Elapsed.TotalMilliseconds);
        }

        var m = Medicion.De(tiempos);
        salida.WriteLine(Medicion.Tabla(
            $"Adaptador Fake, latencia simulada {LatenciaMinimaMs}-{LatenciaMaximaMs} ms (semilla {Semilla}), perfil de 12 dimensiones en 3 instrumentos",
            tiempos, latencias));

        var solicitudes = await EscenarioIA.SolicitudesAsync(app);
        Assert.Equal(Corridas, solicitudes.Resumen.PorResultado[ResultadosSolicitudIA.Exitosa]);
        Assert.Equal(Corridas, latencias.Count); // una sola llamada al proveedor por informe: sin regeneraciones
        Assert.All(tiempos, t => Assert.True(t < Meta.TotalMilliseconds, $"Una corrida tardó {t:F0} ms."));
        Assert.True(m.Maximo < Meta.TotalMilliseconds, $"Máximo {m.Maximo:F0} ms: supera la meta de 30 s (RNF-03).");
    }

    private WebApplicationFactory<Program> AppConFakeLento(Func<int> sortearLatenciaMs, Action<double> registrarLatenciaMs)
    {
        var baseDeDatos = $"testrh-ia06-rendimiento-{Guid.NewGuid()}";
        var app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            EscenarioIA.UsarBasePropia(s, baseDeDatos);
            // El mismo armado que AgregarClienteIA: el adaptador solo existe adentro del decorador real.
            s.RemoveAll<IClienteIA>();
            s.AddScoped<IClienteIA>(sp => new ClienteIAAnonimizador(
                new ConLatencia(new ClienteIAFake(), sortearLatenciaMs, registrarLatenciaMs), sp.GetRequiredService<IAuditoriaRegistro>()));
            s.RemoveAll<IPerfilCalculadoLectura>();
            s.AddSingleton<IPerfilCalculadoLectura>(new EscenarioIA.PerfilFijo(EscenarioIA.PerfilTresInstrumentos));
        }));
        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<TestRH.Infrastructure.Persistence.AppDbContext>().Database.EnsureCreated();
        return app;
    }

    /// <summary>Doble de prueba: demora la respuesta del adaptador como lo haría la red y el modelo.</summary>
    private sealed class ConLatencia(IClienteIA interno, Func<int> sortearMs, Action<double> registrarMs) : IClienteIA
    {
        public async Task<RespuestaClienteIA> GenerarAsync(SolicitudAnonimaIA solicitud, CancellationToken ct = default)
        {
            var reloj = Stopwatch.StartNew();
            await Task.Delay(sortearMs(), ct);
            registrarMs(reloj.Elapsed.TotalMilliseconds);
            return await interno.GenerarAsync(solicitud, ct);
        }
    }
}

/// <summary>Estadísticos de una serie de tiempos en ms. p95 por rango más cercano: el valor en la posición ⌈0,95·n⌉ de la serie ordenada.</summary>
internal sealed record Medicion(int N, double Minimo, double Promedio, double P95, double Maximo)
{
    public static Medicion De(IReadOnlyList<double> ms)
    {
        var orden = ms.Order().ToList();
        var p95 = orden[(int)Math.Ceiling(0.95 * orden.Count) - 1];
        return new(orden.Count, orden[0], orden.Average(), p95, orden[^1]);
    }

    public static string Tabla(string titulo, IReadOnlyList<double> tiempos, IReadOnlyList<double>? latenciasSimuladas = null)
    {
        var c = CultureInfo.InvariantCulture;
        var sb = new StringBuilder().AppendLine(titulo).AppendLine();
        sb.AppendLine(latenciasSimuladas is null ? "| Corrida | Total (ms) |" : "| Corrida | Latencia simulada medida (ms) | Total (ms) | Sobrecarga (ms) |");
        sb.AppendLine(latenciasSimuladas is null ? "|---:|---:|" : "|---:|---:|---:|---:|");
        for (var i = 0; i < tiempos.Count; i++)
            sb.AppendLine(latenciasSimuladas is null
                ? string.Format(c, "| {0} | {1:F0} |", i + 1, tiempos[i])
                : string.Format(c, "| {0} | {1:F0} | {2:F0} | {3:F0} |", i + 1, latenciasSimuladas[i], tiempos[i], tiempos[i] - latenciasSimuladas[i]));
        var m = De(tiempos);
        sb.AppendLine().AppendLine("| n | Mín (ms) | Prom (ms) | p95 (ms) | Máx (ms) | Meta |").AppendLine("|---:|---:|---:|---:|---:|---|");
        sb.AppendLine(string.Format(c, "| {0} | {1:F0} | {2:F0} | {3:F0} | {4:F0} | < 30000 ms: {5} |",
            m.N, m.Minimo, m.Promedio, m.P95, m.Maximo, m.Maximo < 30000 ? "cumple" : "NO cumple"));
        return sb.ToString();
    }
}
