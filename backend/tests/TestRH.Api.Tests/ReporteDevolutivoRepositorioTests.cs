using Microsoft.EntityFrameworkCore;
using TestRH.Application.IA;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

// Datos ficticios.
public class ReporteDevolutivoRepositorioTests
{
    private static readonly Guid EvaluacionId = Guid.Parse("00000000-0000-0000-0000-0000000000e1");
    private readonly DbContextOptions<AppDbContext> opciones =
        new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase($"reportes-{Guid.NewGuid()}").Options;

    private static ReporteDevolutivoGuardado Reporte(string estilo, DateTime fecha) => new(
        Guid.NewGuid(),
        EvaluacionId,
        new ContenidoReporteIA(["Tendés a planificar."], estilo, ["Coordinación de tareas"]),
        fecha,
        RevisadoPorProfesional: false);

    [Fact]
    public async Task Guarda_y_recupera_el_contenido_desde_otro_contexto()
    {
        var guardado = Reporte("Solés organizarte.", new DateTime(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc));
        await using (var db = new AppDbContext(opciones)) await new ReporteDevolutivoRepositorio(db).GuardarAsync(guardado);

        await using var otro = new AppDbContext(opciones);
        var leido = await new ReporteDevolutivoRepositorio(otro).ObtenerAsync(EvaluacionId);

        Assert.NotNull(leido);
        Assert.Equal(guardado.Id, leido.Id);
        Assert.Equal(guardado.Contenido.Fortalezas, leido.Contenido.Fortalezas);
        Assert.Equal(guardado.Contenido.EstiloDeTrabajo, leido.Contenido.EstiloDeTrabajo);
        Assert.Equal(guardado.Contenido.RolesAfines, leido.Contenido.RolesAfines);
        Assert.Equal((guardado.FechaGeneracion, false), (leido.FechaGeneracion, leido.RevisadoPorProfesional));
    }

    [Fact]
    public async Task Marcar_revisado_afecta_solo_al_mas_reciente_y_lo_persiste()
    {
        await using (var db = new AppDbContext(opciones))
        {
            var repo = new ReporteDevolutivoRepositorio(db);
            await repo.GuardarAsync(Reporte("Nuevo.", new DateTime(2026, 11, 3, 10, 0, 0, DateTimeKind.Utc)));
            await repo.GuardarAsync(Reporte("Viejo.", new DateTime(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc)));
            Assert.NotNull(await repo.MarcarRevisadoAsync(EvaluacionId));
        }

        await using var otro = new AppDbContext(opciones);
        var leido = await new ReporteDevolutivoRepositorio(otro).ObtenerAsync(EvaluacionId);

        Assert.Equal(("Nuevo.", true), (leido!.Contenido.EstiloDeTrabajo, leido.RevisadoPorProfesional));
        Assert.Equal(1, await otro.ReportesDevolutivos.CountAsync(r => r.RevisadoPorProfesional));
    }

    [Fact]
    public async Task Sin_reporte_no_hay_nada_que_leer_ni_marcar()
    {
        await using var db = new AppDbContext(opciones);
        var repo = new ReporteDevolutivoRepositorio(db);

        Assert.Null(await repo.ObtenerAsync(EvaluacionId));
        Assert.Null(await repo.MarcarRevisadoAsync(EvaluacionId));
    }
}
