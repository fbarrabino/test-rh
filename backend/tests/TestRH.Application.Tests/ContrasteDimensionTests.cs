using TestRH.Domain.Psicometria;
using Xunit;

namespace TestRH.Application.Tests;

public class ContrasteDimensionTests
{
    [Theory]
    [InlineData(50, 40, 60, "Coincide")]
    [InlineData(40, 40, 60, "Coincide")]
    [InlineData(60, 40, 60, "Coincide")]
    [InlineData(39, 40, 60, "Brecha")]
    [InlineData(61, 40, 60, "AProfundizar")]
    public void Calcula_el_estado_con_limites_incluidos(int percentil, int min, int max, string esperado) =>
        Assert.Equal(esperado, ContrasteDimension.Calcular(percentil, min, max));

    [Fact]
    public void Sin_percentil_o_sin_rango_no_hay_estado()
    {
        Assert.Null(ContrasteDimension.Calcular(null, 40, 60));
        Assert.Null(ContrasteDimension.Calcular(50, null, null));
    }
}
