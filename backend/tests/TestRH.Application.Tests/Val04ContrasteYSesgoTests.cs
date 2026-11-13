using TestRH.Application.Psicometria;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Tests;

// VAL-04. Datos FICTICIOS. Material de la sesión de validación: tres protocolos corridos con los umbrales
// reales de las plantillas predeterminadas (datos, no constantes) y tres perfiles contra su rango requerido.
public class Val04ContrasteYSesgoTests
{
    private static readonly DateTime Ahora = new(2026, 11, 13, 15, 0, 0, DateTimeKind.Utc);

    private static Dictionary<string, ResultadoDeteccion> Correr(int[] opciones, int latenciaMs)
    {
        var plantilla = PlantillasPredeterminadasPsicometria.ObtenerTodas()[0].Definicion;
        var instrumento = Instrumento.Crear("VAL04-FICT", "Instrumento ficticio VAL-04", 1, TiposCorreccion.SumaSimple);
        foreach (var u in plantilla.Umbrales) instrumento.AgregarUmbral(u.Tipo, u.Valor);

        var evaluacionId = Guid.NewGuid();
        var respuestas = new List<Respuesta>();
        for (var i = 0; i < opciones.Length; i++)
        {
            var item = instrumento.AgregarItem(i + 1, $"Enunciado ficticio {i + 1}", i % 5 == 0);
            for (var o = 1; o <= 4; o++) item.AgregarOpcion(o, $"Opción {o}", o);
            respuestas.Add(Respuesta.Crear(evaluacionId, item.Id, item.Opciones[opciones[i] - 1].Id, latenciaMs, Ahora));
        }

        var cadena = CadenaDetectoresValidez.Enlazar(CadenaDetectoresValidez.PorDefecto());
        return CadenaDetectoresValidez.Ejecutar(cadena, ContextoValidez.Crear(instrumento, respuestas)).ToDictionary(r => r.Detector);
    }

    [Fact]
    public void Las_plantillas_definen_los_cinco_umbrales_de_validez()
    {
        string[] esperados = [TiposUmbralValidez.DeseabilidadSocial, TiposUmbralValidez.ConsistenciaDifMax, TiposUmbralValidez.LatenciaMinMs, TiposUmbralValidez.LatenciaPropMax, TiposUmbralValidez.PatronLongitudMax];
        foreach (var p in PlantillasPredeterminadasPsicometria.ObtenerTodas())
            Assert.Equal(esperados.Order(), p.Definicion.Umbrales.Select(u => u.Tipo).Order());
    }

    [Fact]
    public void Protocolo_normal_no_marca_y_el_mecanico_si()
    {
        var normal = Correr([1, 3, 2, 4, 2, 3, 1, 4, 3, 2], 2500);
        Assert.All(normal.Values, r => Assert.False(r.Marcado));

        var mecanico = Correr([2, 2, 2, 2, 2, 2, 2, 2, 2, 2], 600);
        Assert.True(mecanico[CodigosDetectorValidez.PatronMecanico].Marcado);
        Assert.True(mecanico[CodigosDetectorValidez.Latencia].Marcado);
    }

    [Fact]
    public void Deseabilidad_alta_marca_solo_ese_detector()
    {
        var r = Correr([4, 3, 2, 4, 2, 4, 1, 4, 3, 2], 2500);
        Assert.True(r[CodigosDetectorValidez.DeseabilidadSocial].Marcado);
        Assert.False(r[CodigosDetectorValidez.PatronMecanico].Marcado);
    }

    [Theory]
    [InlineData(70, 60, 80, EstadosContraste.Coincide)]
    [InlineData(45, 60, 80, EstadosContraste.Brecha)]
    [InlineData(92, 60, 80, EstadosContraste.AProfundizar)]
    public void Contraste_de_perfiles_ficticios(int percentil, int min, int max, string esperado) =>
        Assert.Equal(esperado, ContrasteDimension.Calcular(percentil, min, max));
}
