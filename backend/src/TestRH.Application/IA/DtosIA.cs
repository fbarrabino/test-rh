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
