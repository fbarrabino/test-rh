using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TestRH.Application.Psicometria;
using TestRH.Domain.Psicometria;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

// Datos ficticios. La cadena de validez corre en el envío definitivo con la DI real (EVA-05, RF-07).
public class ValidezEnvioDefinitivoTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    [Fact]
    public async Task El_envio_persiste_un_resultado_por_detector_y_el_reenvio_no_los_duplica()
    {
        var e = await EscenarioValidez.AsignarAsync(factory.CreateClient);
        await EscenarioValidez.ResponderTodoAsync(e);

        Assert.Equal(HttpStatusCode.OK, (await EscenarioValidez.EnviarAsync(e)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await EscenarioValidez.EnviarAsync(e)).StatusCode);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var resultados = await db.ResultadosValidez.Where(r => r.EvaluacionId == e.Asignada.Id).ToListAsync();

        Assert.Equal(4, resultados.Count);
        Assert.Equal(
            [CodigosDetectorValidez.ConsistenciaInterna, CodigosDetectorValidez.DeseabilidadSocial, CodigosDetectorValidez.Latencia, CodigosDetectorValidez.PatronMecanico],
            resultados.Select(r => r.Detector).Order(StringComparer.Ordinal));
        Assert.Equal(
            [CodigosDetectorValidez.Latencia, CodigosDetectorValidez.PatronMecanico],
            resultados.Where(r => r.Marcado).Select(r => r.Detector).Order(StringComparer.Ordinal));

        var patron = resultados.Single(r => r.Detector == CodigosDetectorValidez.PatronMecanico);
        Assert.Equal((6m, 3m), (patron.Valor, patron.Umbral));
        var latencia = resultados.Single(r => r.Detector == CodigosDetectorValidez.Latencia);
        Assert.Equal((1m, 0.5m), (latencia.Valor, latencia.Umbral));
        var deseabilidad = resultados.Single(r => r.Detector == CodigosDetectorValidez.DeseabilidadSocial);
        Assert.Equal((0.25m, 0.9m, false), (deseabilidad.Valor, deseabilidad.Umbral, deseabilidad.Marcado));

        // La corrección no cambia por la validez: 6 ítems con valor 1.
        var evaluacion = await db.Evaluaciones.Include(x => x.Puntajes).SingleAsync(x => x.Id == e.Asignada.Id);
        Assert.Equal(EstadosEvaluacion.Corregida, evaluacion.Estado);
        Assert.Equal(6m, evaluacion.Puntajes.Single(p => p.Nivel == NivelesPuntaje.Total).ValorBruto);

        // C-10: TieneMarcasValidez sale de los resultados persistidos.
        var lectura = scope.ServiceProvider.GetRequiredService<IEstadoEvaluacionLectura>();
        var estado = Assert.Single(await lectura.ObtenerPorPostulacionAsync(e.Asignada.PostulacionId), x => x.EvaluacionId == e.Asignada.Id);
        Assert.True(estado.TieneMarcasValidez);
    }

    [Fact]
    public async Task Un_detector_registrado_solo_en_el_test_se_suma_a_la_cadena_sin_tocar_los_existentes()
    {
        var app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.AddTransient<IDetectorValidez, DetectorDePruebaApi>()));

        var e = await EscenarioValidez.AsignarAsync(app.CreateClient);
        await EscenarioValidez.ResponderTodoAsync(e);
        Assert.Equal(HttpStatusCode.OK, (await EscenarioValidez.EnviarAsync(e)).StatusCode);

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var resultados = await db.ResultadosValidez.Where(r => r.EvaluacionId == e.Asignada.Id).ToListAsync();

        Assert.Equal(5, resultados.Count);
        var prueba = Assert.Single(resultados, r => r.Detector == DetectorDePruebaApi.CodigoPrueba);
        Assert.Equal(6m, prueba.Valor);
        Assert.Equal(2, resultados.Count(r => r.Marcado)); // los cuatro de siempre no cambian
    }

    private sealed class DetectorDePruebaApi : DetectorValidezBase
    {
        public const string CodigoPrueba = "PRUEBA_FICTICIA_API";
        public override string Codigo => CodigoPrueba;

        protected override ResultadoDeteccion Detectar(ContextoValidez contexto) =>
            new(Codigo, contexto.Respuestas.Count, 0m, false, $"Respuestas analizadas: {contexto.Respuestas.Count}.");
    }
}
