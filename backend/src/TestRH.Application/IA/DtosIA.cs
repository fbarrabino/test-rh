namespace TestRH.Application.IA;

// ---------- Contrato C-7: REST de IA hacia el frontend (docs/arquitectura/contratos-ia.md) ----------

/// <summary>Estados del informe y del reporte devolutivo (el candidato nunca ve NoDisponible: ve Pendiente).</summary>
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

/// <summary>Reporte devolutivo (RF-11): autoconocimiento, sin datos del puesto ni del resultado del proceso.</summary>
public sealed record ContenidoReporteIA(
    IReadOnlyList<string> Fortalezas,
    string EstiloDeTrabajo,
    IReadOnlyList<string> RolesAfines);

/// <summary>Lo que ve el Administrador para revisar el reporte antes de entregarlo (D-07, D-16).</summary>
public sealed record ReporteRevisionDto(
    Guid EvaluacionId,
    string Estado,
    ContenidoReporteIA? Contenido,
    bool RevisadoPorProfesional,
    DateTime? FechaGeneracion);

/// <summary>Lo que ve el candidato: contenido solo si el reporte ya fue revisado.</summary>
public sealed record ReporteCandidatoDto(
    Guid EvaluacionId,
    string Estado,
    ContenidoReporteIA? Contenido,
    DateTime? FechaGeneracion);

/// <summary>SinReporte: se pidió revisar un reporte que todavía no se generó (409).</summary>
public enum ResultadoPedidoIA { Ok, NoEncontrada, NoCorregida, NoDisponible, SinReporte }

public sealed record ResultadoInformeIA(ResultadoPedidoIA Resultado, InformeIADto? Informe = null);

public sealed record ResultadoReporteIA(ResultadoPedidoIA Resultado, ReporteRevisionDto? Reporte = null);

// ---------- Consulta de SolicitudIA para el Administrador (IA-05, RF-10) ----------

/// <summary>Una página de solicitudes al proveedor y el resumen de todo el filtro. Solo metadatos: nunca prompt ni respuesta.</summary>
public sealed record SolicitudesIAPaginaDto(
    IReadOnlyList<SolicitudIADto> Items,
    int Page,
    int PageSize,
    int Total,
    ResumenSolicitudesIADto Resumen);

/// <summary>Tipo: InformePerfil o ReporteDevolutivo (columna agregada en IA-04).</summary>
public sealed record SolicitudIADto(
    Guid Id, Guid EvaluacionId, string Tipo, DateTime FechaHora, string Resultado, string ModeloVersion, int DuracionMs);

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
