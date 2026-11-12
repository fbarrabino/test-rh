namespace TestRH.Application.Gestion;

/// <summary>
/// Contrato C-3 (GES-03): perfil requerido por dimensiones de un puesto, expuesto al módulo de Evaluación (EVA-06).
/// </summary>
public interface IPerfilRequeridoLectura
{
    Task<IReadOnlyList<RangoDimensionRequeridoDto>> ObtenerPorPuestoAsync(Guid puestoId, CancellationToken ct = default);
}

public sealed record RangoDimensionRequeridoDto(
    string InstrumentoCodigo,
    string DimensionCodigo,
    decimal ValorMin,
    decimal ValorMax);
