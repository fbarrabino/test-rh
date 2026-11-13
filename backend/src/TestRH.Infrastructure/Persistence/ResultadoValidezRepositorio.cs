using Microsoft.EntityFrameworkCore;
using TestRH.Application.Psicometria;
using TestRH.Domain.Psicometria;

namespace TestRH.Infrastructure.Persistence;

/// <summary>Resultados de validez (RF-07). No guarda ni confirma: eso lo hace la unidad de trabajo.</summary>
public sealed class ResultadoValidezRepositorio(AppDbContext db) : IResultadoValidezRepositorio
{
    public async Task ReemplazarAsync(Guid evaluacionId, IReadOnlyCollection<ResultadoValidez> resultados, CancellationToken ct = default)
    {
        var anteriores = await db.ResultadosValidez.Where(r => r.EvaluacionId == evaluacionId).ToListAsync(ct);
        db.ResultadosValidez.RemoveRange(anteriores);
        db.ResultadosValidez.AddRange(resultados);
    }

    public async Task<IReadOnlyList<ResultadoValidez>> ListarPorEvaluacionAsync(Guid evaluacionId, CancellationToken ct = default) =>
        await db.ResultadosValidez
            .AsNoTracking()
            .Where(r => r.EvaluacionId == evaluacionId)
            .OrderBy(r => r.Detalle)
            .ThenBy(r => r.Detector)
            .ToListAsync(ct);

    public async Task<IReadOnlySet<Guid>> EvaluacionesConMarcasAsync(IReadOnlyCollection<Guid> evaluacionIds, CancellationToken ct = default)
    {
        if (evaluacionIds.Count == 0) return new HashSet<Guid>();

        var ids = await db.ResultadosValidez
            .Where(r => r.Marcado && evaluacionIds.Contains(r.EvaluacionId))
            .Select(r => r.EvaluacionId)
            .Distinct()
            .ToListAsync(ct);
        return ids.ToHashSet();
    }
}
