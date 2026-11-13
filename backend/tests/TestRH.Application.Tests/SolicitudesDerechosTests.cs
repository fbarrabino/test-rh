using TestRH.Domain.Gestion;

namespace TestRH.Application.Tests;

public sealed class SolicitudesDerechosTests
{
    [Fact]
    public void SolicitudDerechos_plazo_legal_acceso_10_dias_corridos_y_supresion_5_dias_habiles()
    {
        // Viernes 2026-11-06 12:00 UTC
        var viernes = new DateTime(2026, 11, 6, 12, 0, 0, DateTimeKind.Utc);

        var solAcceso = SolicitudDerechos.Crear(Guid.NewGuid(), TiposSolicitudDerechos.Acceso, viernes);
        Assert.Equal(viernes.AddDays(10), solAcceso.CalcularFechaVencimientoLegal());

        // 5 días hábiles desde viernes 6/11 saltea sábado 7, domingo 8 -> vence viernes 13/11
        var solSupresion = SolicitudDerechos.Crear(Guid.NewGuid(), TiposSolicitudDerechos.Supresion, viernes);
        Assert.Equal(new DateTime(2026, 11, 13, 12, 0, 0, DateTimeKind.Utc), solSupresion.CalcularFechaVencimientoLegal());
    }

    [Fact]
    public void SolicitudDerechos_ciclo_de_vida_no_permite_reabrir_solicitud_resuelta_o_rechazada()
    {
        var ahora = DateTime.UtcNow;
        var solicitud = SolicitudDerechos.Crear(Guid.NewGuid(), TiposSolicitudDerechos.Rectificacion, ahora);
        Assert.Equal(EstadosSolicitudDerechos.Pendiente, solicitud.Estado);

        solicitud.MarcarEnRevision("Verificando documentación.");
        Assert.Equal(EstadosSolicitudDerechos.EnRevision, solicitud.Estado);

        solicitud.Resolver(ahora.AddHours(2), "Datos actualizados.");
        Assert.Equal(EstadosSolicitudDerechos.Resuelta, solicitud.Estado);
        Assert.NotNull(solicitud.FechaResolucion);

        Assert.Throws<InvalidOperationException>(() => solicitud.MarcarEnRevision("Intento reabrir"));
        Assert.Throws<InvalidOperationException>(() => solicitud.Rechazar(ahora, "Intento rechazar"));
    }
}
