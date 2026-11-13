using Microsoft.EntityFrameworkCore;
using TestRH.Application.Psicometria;

namespace TestRH.Infrastructure.Persistence;

/// <summary>Adaptador del contrato C-2: existencia de puestos de Gestión sin FK entre esquemas.</summary>
public sealed class ContratoPuestos(AppDbContext db) : IContratoPuestos
{
    public Task<bool> ExistePuestoAsync(Guid puestoId, CancellationToken ct = default) =>
        db.Puestos.AsNoTracking().AnyAsync(p => p.Id == puestoId, ct);
}
