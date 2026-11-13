using TestRH.Domain.Gestion;

namespace TestRH.Application.Tests;

public sealed class GestionPuestosTests
{
    [Fact]
    public void Puesto_crear_actualizar_y_reemplazar_perfil_normaliza_y_valida_rangos()
    {
        var empresaId = Guid.NewGuid();
        var puesto = Puesto.Crear(empresaId, "  Analista Funcional ", " Relevar y documentar requerimientos ");

        Assert.Equal("Analista Funcional", puesto.Titulo);
        Assert.Equal("Relevar y documentar requerimientos", puesto.Descripcion);
        Assert.True(puesto.Activo);
        Assert.Empty(puesto.Dimensiones);

        puesto.Actualizar("Analista Funcional Sr.", "Liderar análisis funcional");
        Assert.Equal("Analista Funcional Sr.", puesto.Titulo);

        puesto.ReemplazarPerfil([
            ("cps-fict", "trab_equipo", 4m, 8m),
            ("CPS-FICT", "ORIENT_RES", 5m, 8m),
        ]);

        Assert.Equal(2, puesto.Dimensiones.Count);
        Assert.Equal("CPS-FICT", puesto.Dimensiones[0].InstrumentoCodigo);
        Assert.Equal("TRAB_EQUIPO", puesto.Dimensiones[0].DimensionCodigo);
        Assert.Equal(4m, puesto.Dimensiones[0].ValorMin);
        Assert.Equal(8m, puesto.Dimensiones[0].ValorMax);
    }

    [Fact]
    public void PuestoDimension_valorMin_mayor_que_valorMax_lanza_excepcion()
    {
        Assert.Throws<ArgumentException>(() =>
            PuestoDimension.Crear(Guid.NewGuid(), "CPS-FICT", "TRAB_EQUIPO", 9m, 4m));
    }

    [Fact]
    public void Puesto_reemplazar_perfil_con_dimension_duplicada_lanza_excepcion()
    {
        var puesto = Puesto.Crear(Guid.NewGuid(), "Desarrollador", "Backend .NET");

        Assert.Throws<ArgumentException>(() =>
            puesto.ReemplazarPerfil([
                ("CPS-FICT", "TRAB_EQUIPO", 4m, 8m),
                ("cps-fict", "trab_equipo", 5m, 7m),
            ]));
    }
}
