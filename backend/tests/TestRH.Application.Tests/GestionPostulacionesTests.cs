using TestRH.Domain.Gestion;

namespace TestRH.Application.Tests;

public sealed class GestionPostulacionesTests
{
    [Fact]
    public void Postulacion_transiciones_validas_actualizan_estado()
    {
        var postulacion = Postulacion.Registrar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        Assert.Equal(Postulacion.Registrada, postulacion.Estado);

        postulacion.CambiarEstado(Postulacion.EnEvaluacion);
        Assert.Equal(Postulacion.EnEvaluacion, postulacion.Estado);

        postulacion.CambiarEstado(Postulacion.Evaluada);
        Assert.Equal(Postulacion.Evaluada, postulacion.Estado);

        postulacion.CambiarEstado(Postulacion.EnEntrevista);
        Assert.Equal(Postulacion.EnEntrevista, postulacion.Estado);

        postulacion.CambiarEstado(Postulacion.Cerrada);
        Assert.Equal(Postulacion.Cerrada, postulacion.Estado);
    }

    [Theory]
    [InlineData(Postulacion.Cerrada, Postulacion.EnEvaluacion)]
    [InlineData(Postulacion.Cerrada, Postulacion.Registrada)]
    [InlineData(Postulacion.Evaluada, Postulacion.Registrada)]
    [InlineData(Postulacion.EnEntrevista, Postulacion.EnEvaluacion)]
    public void Postulacion_transiciones_invalidas_lanzan_excepcion(string desde, string hacia)
    {
        var postulacion = Postulacion.Registrar(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTime.UtcNow);
        if (desde != Postulacion.Registrada)
        {
            if (desde == Postulacion.Evaluada)
            {
                postulacion.CambiarEstado(Postulacion.Evaluada);
            }
            else if (desde == Postulacion.EnEntrevista)
            {
                postulacion.CambiarEstado(Postulacion.Evaluada);
                postulacion.CambiarEstado(Postulacion.EnEntrevista);
            }
            else if (desde == Postulacion.Cerrada)
            {
                postulacion.CambiarEstado(Postulacion.Cerrada);
            }
        }

        Assert.Throws<InvalidOperationException>(() => postulacion.CambiarEstado(hacia));
    }
}
