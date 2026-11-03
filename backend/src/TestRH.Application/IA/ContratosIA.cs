namespace TestRH.Application.IA;

/// <summary>
/// Puerto hacia el proveedor de IA (ADR 0007). El contenedor de DI lo resuelve siempre con
/// <see cref="ClienteIAAnonimizador"/>; los adaptadores concretos nunca se exponen bajo esta interfaz (RF-08).
/// </summary>
public interface IClienteIA
{
    Task<RespuestaClienteIA> GenerarAsync(SolicitudAnonimaIA solicitud, CancellationToken ct = default);
}

public enum TipoSalidaIA { InformePerfil, ReporteDevolutivo }

/// <summary>Lo único que puede viajar al proveedor: la lista blanca de docs/arquitectura/contratos-ia.md.</summary>
public sealed record SolicitudAnonimaIA(
    TipoSalidaIA Tipo,
    string Instrucciones,
    IReadOnlyList<DimensionAnonimaIA> Dimensiones,
    IReadOnlyList<MarcaValidezIA> MarcasValidez);

/// <summary>Rango requerido y estado van null en el reporte devolutivo (RF-11).</summary>
public sealed record DimensionAnonimaIA(
    string Codigo,
    string Nombre,
    decimal ValorBruto,
    decimal? Percentil,
    string? Descriptor,
    decimal? RequeridoMinimo = null,
    decimal? RequeridoMaximo = null,
    string? Estado = null);

public sealed record MarcaValidezIA(string Detector, bool Superado);

public sealed record RespuestaClienteIA(string Texto, string ModeloVersion);

/// <summary>Falla cerrada: la solicitud no llegó al proveedor. El mensaje nunca incluye el dato detectado.</summary>
public sealed class EnvioIABloqueadoException(Guid intentoId, string motivo)
    : Exception($"Envío a la IA bloqueado: {motivo}")
{
    /// <summary>Id del intento, el mismo que queda en la auditoría y en SolicitudIA.</summary>
    public Guid IntentoId { get; } = intentoId;
    public string Motivo { get; } = motivo;
}
