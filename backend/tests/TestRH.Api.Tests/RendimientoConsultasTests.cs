using System.Diagnostics;
using System.Net;
using TestRH.Domain;
using Xunit.Abstractions;

namespace TestRH.Api.Tests;

/// <summary>
/// RNF-03: las consultas habituales responden en menos de 2 s. 20 corridas por endpoint de listado
/// (más una de calentamiento descartada) por la API completa, sobre EF Core InMemory y datos FICTICIOS.
/// </summary>
public class RendimientoConsultasTests(TestRHFactory factory, ITestOutputHelper salida) : IClassFixture<TestRHFactory>
{
    private const int Corridas = 20;
    private const double MetaMs = 2000;

    [Theory]
    [InlineData("/api/empresas")]
    [InlineData("/api/puestos")]
    [InlineData("/api/postulaciones")]
    [InlineData("/api/tablero")]
    [InlineData("/api/instrumentos")]
    [InlineData("/api/baterias")]
    [InlineData("/api/evaluaciones")]
    public async Task Las_consultas_habituales_responden_en_menos_de_2_s(string ruta)
    {
        var cliente = EscenarioIA.ClienteConRol(factory, Roles.Administrador);
        await cliente.GetAsync(ruta); // calentamiento (JIT, primera conexión)

        var tiempos = new List<double>();
        for (var i = 0; i < Corridas; i++)
        {
            var reloj = Stopwatch.StartNew();
            var r = await cliente.GetAsync(ruta);
            reloj.Stop();
            Assert.True((int)r.StatusCode < 500, $"{ruta} devolvió {(int)r.StatusCode}.");
            tiempos.Add(reloj.Elapsed.TotalMilliseconds);
        }

        tiempos.Sort();
        var p95 = tiempos[(int)Math.Ceiling(0.95 * tiempos.Count) - 1];
        salida.WriteLine($"{ruta}: n={Corridas} mín={tiempos[0]:F1} prom={tiempos.Average():F1} p95={p95:F1} máx={tiempos[^1]:F1} ms");
        Assert.True(tiempos[^1] < MetaMs, $"{ruta}: máximo {tiempos[^1]:F0} ms supera 2 s (RNF-03).");
    }
}
