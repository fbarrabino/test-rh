using Microsoft.EntityFrameworkCore;
using TestRH.Application.IA;
using TestRH.Domain.IA;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

// Datos ficticios.
public class SolicitudIARepositorioTests
{
    private static readonly Guid EvaluacionId = Guid.Parse("00000000-0000-0000-0000-0000000000e1");
    private readonly DbContextOptions<AppDbContext> opciones =
        new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase($"solicitudes-{Guid.NewGuid()}").Options;

    private static SolicitudIARegistro Solicitud(string resultado, DateTime fecha, TipoSalidaIA tipo = TipoSalidaIA.InformePerfil) =>
        new(Guid.NewGuid(), EvaluacionId, tipo, fecha, resultado, "modelo-ficticio", 850);

    [Fact]
    public async Task Registra_cada_solicitud_con_sus_metadatos()
    {
        var registrada = Solicitud(ResultadosSolicitudIA.Exitosa, new DateTime(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc));
        await using (var db = new AppDbContext(opciones)) await new SolicitudIARepositorio(db).RegistrarAsync(registrada);

        await using var otro = new AppDbContext(opciones);
        var fila = await otro.SolicitudesIA.SingleAsync();

        Assert.Equal(
            (registrada.Id, registrada.EvaluacionId, "InformePerfil", registrada.FechaHora, registrada.Resultado, registrada.ModeloVersion, registrada.DuracionMs),
            (fila.Id, fila.EvaluacionId, fila.Tipo, fila.FechaHora, fila.Resultado, fila.ModeloVersion, fila.DuracionMs));
    }

    [Fact]
    public async Task Devuelve_el_resultado_de_la_solicitud_mas_reciente_de_la_evaluacion_y_del_tipo()
    {
        await using var db = new AppDbContext(opciones);
        var repo = new SolicitudIARepositorio(db);
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Timeout, new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc)));
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Exitosa, new DateTime(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc)));
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Error, new DateTime(2026, 11, 3, 11, 0, 0, DateTimeKind.Utc), TipoSalidaIA.ReporteDevolutivo));

        Assert.Equal(ResultadosSolicitudIA.Timeout, await repo.ObtenerUltimoResultadoAsync(EvaluacionId, TipoSalidaIA.InformePerfil));
        Assert.Equal(ResultadosSolicitudIA.Error, await repo.ObtenerUltimoResultadoAsync(EvaluacionId, TipoSalidaIA.ReporteDevolutivo));
        Assert.Null(await repo.ObtenerUltimoResultadoAsync(Guid.NewGuid(), TipoSalidaIA.InformePerfil));
    }

    [Fact]
    public void SolicitudIA_solo_tiene_metadatos_y_nunca_el_contenido_enviado_o_recibido()
    {
        var propiedades = typeof(SolicitudIA).GetProperties().Select(p => p.Name).Order();

        Assert.Equal(["DuracionMs", "EvaluacionId", "FechaHora", "Id", "ModeloVersion", "Resultado", "Tipo"], propiedades);
    }
}
