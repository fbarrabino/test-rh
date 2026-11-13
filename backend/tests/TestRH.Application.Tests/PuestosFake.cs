using TestRH.Application.Psicometria;

namespace TestRH.Application.Tests;

/// <summary>Fake del contrato C-2: todo puesto existe salvo los configurados como inexistentes.</summary>
public sealed class PuestosFake(params Guid[] inexistentes) : IContratoPuestos
{
    public Task<bool> ExistePuestoAsync(Guid puestoId, CancellationToken ct = default) =>
        Task.FromResult(!inexistentes.Contains(puestoId));
}
