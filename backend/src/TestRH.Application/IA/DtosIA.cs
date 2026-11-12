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
