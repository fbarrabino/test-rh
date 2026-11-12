using TestRH.Domain.Psicometria;

namespace TestRH.Application.Tests;

// Datos ficticios. Edición de baterías en el dominio (EVA-01): nombre, instrumentos y orden.
public class BateriaTests
{
    private static Instrumento Inst(string codigo, bool activo = true) =>
        Instrumento.Crear(codigo, $"Instrumento Ficticio {codigo}", 1, TiposCorreccion.SumaSimple, activo);

    private static (Bateria Bateria, Instrumento A, Instrumento B) BateriaConDos()
    {
        var a = Inst("BAT-A");
        var b = Inst("BAT-B");
        var bateria = Bateria.Crear("Batería Ficticia");
        bateria.AgregarInstrumento(a, 1);
        bateria.AgregarInstrumento(b, 2);
        return (bateria, a, b);
    }

    [Fact]
    public void Reemplazar_instrumentos_cambia_el_orden_quita_y_agrega_sin_tocar_el_puesto()
    {
        var (bateria, a, b) = BateriaConDos();
        var c = Inst("BAT-C");
        var filaDeB = bateria.Instrumentos.Single(bi => bi.InstrumentoId == b.Id);

        bateria.ReemplazarInstrumentos([(b, 1), (c, 2)]);

        Assert.Equal([(b.Id, 1), (c.Id, 2)], bateria.Instrumentos.OrderBy(bi => bi.Orden).Select(bi => (bi.InstrumentoId, bi.Orden)));
        Assert.DoesNotContain(bateria.Instrumentos, bi => bi.InstrumentoId == a.Id);
        Assert.Same(filaDeB, bateria.Instrumentos.Single(bi => bi.InstrumentoId == b.Id)); // conserva la fila, solo cambia el orden
        Assert.Equal(Bateria.PuestoGeneralId, bateria.PuestoId);
    }

    public static TheoryData<string> CasosInvalidos => ["vacia", "inactivo", "instrumento repetido", "orden repetido", "orden cero"];

    [Theory]
    [MemberData(nameof(CasosInvalidos))]
    public void Una_lista_invalida_se_rechaza_y_la_bateria_queda_como_estaba(string caso)
    {
        var (bateria, a, b) = BateriaConDos();
        var antes = bateria.Instrumentos.Select(bi => (bi.InstrumentoId, bi.Orden)).ToList();
        IReadOnlyCollection<(Instrumento, int)> nuevos = caso switch
        {
            "vacia" => [],
            "inactivo" => [(a, 1), (Inst("BAT-INACTIVO", activo: false), 2)],
            "instrumento repetido" => [(a, 1), (a, 2)],
            "orden repetido" => [(a, 1), (b, 1)],
            _ => [(a, 0)],
        };

        var ex = Record.Exception(() => bateria.ReemplazarInstrumentos(nuevos));

        Assert.True(ex is ArgumentException or InvalidOperationException, $"Excepción inesperada: {ex?.GetType().Name}");
        Assert.Equal(antes, bateria.Instrumentos.Select(bi => (bi.InstrumentoId, bi.Orden)));
    }

    [Fact]
    public void Renombrar_recorta_el_nombre_y_rechaza_uno_vacio()
    {
        var (bateria, _, _) = BateriaConDos();

        bateria.Renombrar("  Batería Renombrada  ");
        Assert.Equal("Batería Renombrada", bateria.Nombre);

        Assert.Throws<ArgumentException>(() => bateria.Renombrar("   "));
        Assert.Equal("Batería Renombrada", bateria.Nombre);
    }
}
