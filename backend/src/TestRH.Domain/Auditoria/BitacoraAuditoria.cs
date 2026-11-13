using System.Text.RegularExpressions;

namespace TestRH.Domain.Auditoria;

public static class AccionesAuditoria
{
    public const string Creacion = "Creacion";
    public const string Modificacion = "Modificacion";
    public const string Consulta = "Consulta";
    public const string BajaLogica = "BajaLogica";
    public const string Anonimizacion = "Anonimizacion";
    public const string ConsentimientoRegistrado = "ConsentimientoRegistrado";
    public const string EvaluacionEnviadaYCorregida = "EvaluacionEnviadaYCorregida";
    public const string EnvioIABloqueado = "EnvioIABloqueado";
    public const string EnvioIA = "EnvioIA";
}

/// <summary>
/// Excepción de falla cerrada cuando el detalle de auditoría intenta incluir datos personales (correo, teléfono o documento).
/// El mensaje nunca incluye el dato detectado.
/// </summary>
public sealed class DetalleAuditoriaConDatosPersonalesException(string tipoDatoDetectado)
    : InvalidOperationException($"El detalle de auditoría fue rechazado por contener un posible dato personal ({tipoDatoDetectado}).")
{
    public string TipoDatoDetectado { get; } = tipoDatoDetectado;
}

/// <summary>
/// Bitácora de auditoría de solo inserción (esquema <c>auditoria</c>, RF-13, RNF-02).
/// El campo <see cref="Detalle"/> nunca almacena datos personales identificatorios.
/// </summary>
public sealed partial class BitacoraAuditoria
{
    private BitacoraAuditoria() { }

    public Guid Id { get; private set; }
    public Guid? UsuarioId { get; private set; }
    public DateTime FechaHora { get; private set; }
    public string Accion { get; private set; } = "";
    public string Entidad { get; private set; } = "";
    public Guid EntidadId { get; private set; }
    public string Detalle { get; private set; } = "";

    public static BitacoraAuditoria Crear(
        Guid? usuarioId,
        DateTime fechaHoraUtc,
        string accion,
        string entidad,
        Guid entidadId,
        string detalle)
    {
        if (string.IsNullOrWhiteSpace(accion))
            throw new ArgumentException("La acción de auditoría es obligatoria.", nameof(accion));
        if (string.IsNullOrWhiteSpace(entidad))
            throw new ArgumentException("La entidad auditada es obligatoria.", nameof(entidad));

        var detalleLimpio = (detalle ?? string.Empty).Trim();
        ValidarDetalleSinDatosPersonales(detalleLimpio);

        return new BitacoraAuditoria
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            FechaHora = fechaHoraUtc,
            Accion = accion.Trim(),
            Entidad = entidad.Trim(),
            EntidadId = entidadId,
            Detalle = detalleLimpio,
        };
    }

    public static void ValidarDetalleSinDatosPersonales(string detalle)
    {
        if (string.IsNullOrEmpty(detalle)) return;

        // Quitar UUIDs y marcas de tiempo ISO-8601 antes de evaluar patrones numéricos.
        var sinUuids = RegexUuid().Replace(detalle, " ");
        var sinFechas = RegexFechaIso().Replace(sinUuids, " ");

        if (RegexCorreo().IsMatch(sinFechas))
            throw new DetalleAuditoriaConDatosPersonalesException("CorreoElectronico");

        if (RegexCuitConGuiones().IsMatch(sinFechas) || RegexDniConPuntos().IsMatch(sinFechas))
            throw new DetalleAuditoriaConDatosPersonalesException("Documento");

        if (RegexTelefono().IsMatch(sinFechas))
            throw new DetalleAuditoriaConDatosPersonalesException("Telefono");

        if (RegexSecuenciaDigitosSensible().IsMatch(sinFechas))
            throw new DetalleAuditoriaConDatosPersonalesException("DocumentoOTelefono");
    }

    [GeneratedRegex(@"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b")]
    private static partial Regex RegexUuid();

    [GeneratedRegex(@"\b\d{4}-\d{2}-\d{2}(?:[T\s]\d{2}:\d{2}(?::\d{2}(?:\.\d+)?)?(?:Z|[+-]\d{2}:?\d{2})?)?\b")]
    private static partial Regex RegexFechaIso();

    [GeneratedRegex(@"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}")]
    private static partial Regex RegexCorreo();

    [GeneratedRegex(@"\b(?:20|23|24|27|30|33|34)-\d{8}-\d\b")]
    private static partial Regex RegexCuitConGuiones();

    [GeneratedRegex(@"\b\d{1,2}\.\d{3}\.\d{3}\b")]
    private static partial Regex RegexDniConPuntos();

    [GeneratedRegex(@"(?:\+\d{1,3}[\s-]?)?(?:\(\d{2,4}\)[\s-]?\d{3,4}[\s-]?\d{4}|\b(?:11|15|2\d{2,3}|3\d{2,3})[\s-]\d{3,4}[\s-]\d{4}\b)")]
    private static partial Regex RegexTelefono();

    [GeneratedRegex(@"\b\d{7,15}\b")]
    private static partial Regex RegexSecuenciaDigitosSensible();
}
