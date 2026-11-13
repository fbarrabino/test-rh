namespace TestRH.Application.IA;

// ---------- Contrato C-7: REST de IA hacia el frontend (docs/arquitectura/contratos-ia.md) ----------

public static class EstadosInformeIA
{
    public const string Generado = "Generado";
    public const string Pendiente = "Pendiente";
    public const string NoDisponible = "NoDisponible";
}

public sealed record InformeIADto(
    Guid EvaluacionId,
    string Estado,
    ContenidoInformeIA? Contenido,
    IReadOnlyList<string>? GuiaEntrevista,
    DateTime? FechaGeneracion,
    string? ModeloVersion);

public sealed record ContenidoInformeIA(
    string Resumen,
    IReadOnlyList<DimensionInformeIA> Dimensiones,
    IReadOnlyList<string> Coincidencias,
    IReadOnlyList<string> Brechas,
    IReadOnlyList<string> AspectosAProfundizar);

public sealed record DimensionInformeIA(string Codigo, string Nombre, string Descripcion);

public enum ResultadoPedidoIA { Ok, NoEncontrada, NoCorregida, NoDisponible }

public sealed record ResultadoInformeIA(ResultadoPedidoIA Resultado, InformeIADto? Informe = null);

// ---------- Consulta de SolicitudIA para el Administrador (IA-05, RF-10) ----------

/// <summary>Una página de solicitudes al proveedor y el resumen de todo el filtro. Solo metadatos: nunca prompt ni respuesta.</summary>
public sealed record SolicitudesIAPaginaDto(
    IReadOnlyList<SolicitudIADto> Items,
    int Page,
    int PageSize,
    int Total,
    ResumenSolicitudesIADto Resumen);

public sealed record SolicitudIADto(Guid Id, Guid EvaluacionId, DateTime FechaHora, string Resultado, string ModeloVersion, int DuracionMs);

/// <summary>
/// Sobre el mismo filtro que la página. TasaError: proporción (0 a 1, cuatro decimales) de solicitudes cuyo resultado
/// no es Exitosa. PorResultado trae siempre los seis valores de <see cref="ResultadosSolicitudIA"/>, con 0 si no hubo.
/// </summary>
public sealed record ResumenSolicitudesIADto(
    int Cantidad,
    int DuracionPromedioMs,
    decimal TasaError,
    IReadOnlyDictionary<string, int> PorResultado);

/// <summary>Parámetros de la consulta tal como llegan. Desde y Hasta se pasan a UTC.</summary>
public sealed record ConsultaSolicitudesIA(
    DateTimeOffset? Desde,
    DateTimeOffset? Hasta,
    string? Resultado,
    int Page = 1,
    int PageSize = ServicioConsultaSolicitudesIA.PageSizePorDefecto);

/// <summary>Pagina es null si hubo errores de validación (400).</summary>
public sealed record ResultadoConsultaSolicitudesIA(SolicitudesIAPaginaDto? Pagina, IReadOnlyList<string> Errores);
