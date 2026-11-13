using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TestRH.Application.IA;
using TestRH.Domain.IA;

namespace TestRH.Infrastructure.Persistence;

/// <summary>ReporteDevolutivo con EF Core (RF-11). Guarda cada generación y trabaja siempre sobre la más reciente.</summary>
public sealed class ReporteDevolutivoRepositorio(AppDbContext db) : IReporteDevolutivoRepositorio
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<ReporteDevolutivoGuardado?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default) =>
        await UltimoAsync(evaluacionId, ct) is { } r
            ? new(r.Id, r.EvaluacionId, JsonSerializer.Deserialize<ContenidoReporteIA>(r.Contenido, Json)!, r.FechaGeneracion, r.RevisadoPorProfesional)
            : null;

    public async Task GuardarAsync(ReporteDevolutivoGuardado reporte, CancellationToken ct = default)
    {
        db.ReportesDevolutivos.Add(ReporteDevolutivo.Crear(
            reporte.Id, reporte.EvaluacionId, JsonSerializer.Serialize(reporte.Contenido, Json), reporte.FechaGeneracion));
        await db.SaveChangesAsync(ct);
    }

    public async Task<Guid?> MarcarRevisadoAsync(Guid evaluacionId, CancellationToken ct = default)
    {
        if (await UltimoAsync(evaluacionId, ct) is not { } r) return null;
        r.MarcarRevisado();
        await db.SaveChangesAsync(ct);
        return r.Id;
    }

    private Task<ReporteDevolutivo?> UltimoAsync(Guid evaluacionId, CancellationToken ct) =>
        db.ReportesDevolutivos
            .Where(r => r.EvaluacionId == evaluacionId)
            .OrderByDescending(r => r.FechaGeneracion)
            .FirstOrDefaultAsync(ct);
}
