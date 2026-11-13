namespace TestRH.Domain.Gestion;

public static class TiposSolicitudDerechos
{
    public const string Acceso = "Acceso";
    public const string Rectificacion = "Rectificacion";
    public const string Supresion = "Supresion";

    public static readonly IReadOnlyList<string> Todos = [Acceso, Rectificacion, Supresion];

    public static bool EsValido(string? tipo) =>
        !string.IsNullOrWhiteSpace(tipo) && Todos.Contains(tipo.Trim(), StringComparer.Ordinal);
}

public static class EstadosSolicitudDerechos
{
    public const string Pendiente = "Pendiente";
    public const string EnRevision = "EnRevision";
    public const string Resuelta = "Resuelta";
    public const string Rechazada = "Rechazada";

    public static readonly IReadOnlyList<string> Todos = [Pendiente, EnRevision, Resuelta, Rechazada];
}

/// <summary>
/// Solicitud de ejercicio de derechos sobre datos personales (Acceso, Rectificación o Supresión)
/// presentada por un candidato (esquema <c>gestion</c>, RF-15, RNF-02, ADR 0004).
/// </summary>
public sealed class SolicitudDerechos
{
    private SolicitudDerechos() { }

    public Guid Id { get; private set; }
    public Guid CandidatoId { get; private set; }
    public string Tipo { get; private set; } = TiposSolicitudDerechos.Acceso;
    public string Estado { get; private set; } = EstadosSolicitudDerechos.Pendiente;
    public DateTime FechaSolicitud { get; private set; }
    public DateTime? FechaResolucion { get; private set; }
    public string Observaciones { get; private set; } = "";

    public static SolicitudDerechos Crear(
        Guid candidatoId,
        string tipo,
        DateTime fechaSolicitudUtc,
        string? observaciones = null)
    {
        if (candidatoId == Guid.Empty)
            throw new ArgumentException("El candidato solicitante es obligatorio.", nameof(candidatoId));
        if (!TiposSolicitudDerechos.EsValido(tipo))
            throw new ArgumentException($"El tipo de solicitud '{tipo}' no es válido.", nameof(tipo));

        return new SolicitudDerechos
        {
            Id = Guid.NewGuid(),
            CandidatoId = candidatoId,
            Tipo = tipo.Trim(),
            Estado = EstadosSolicitudDerechos.Pendiente,
            FechaSolicitud = fechaSolicitudUtc,
            FechaResolucion = null,
            Observaciones = string.IsNullOrWhiteSpace(observaciones) ? "Solicitud registrada por el titular." : observaciones.Trim(),
        };
    }

    public void MarcarEnRevision(string? observaciones)
    {
        AsegurarNoCerrada();
        Estado = EstadosSolicitudDerechos.EnRevision;
        if (!string.IsNullOrWhiteSpace(observaciones))
            Observaciones = observaciones.Trim();
    }

    public void Resolver(DateTime fechaResolucionUtc, string? observaciones)
    {
        AsegurarNoCerrada();
        Estado = EstadosSolicitudDerechos.Resuelta;
        FechaResolucion = fechaResolucionUtc;
        if (!string.IsNullOrWhiteSpace(observaciones))
            Observaciones = observaciones.Trim();
    }

    public void Rechazar(DateTime fechaResolucionUtc, string observaciones)
    {
        AsegurarNoCerrada();
        if (string.IsNullOrWhiteSpace(observaciones))
            throw new ArgumentException("Las observaciones son obligatorias al rechazar una solicitud.", nameof(observaciones));

        Estado = EstadosSolicitudDerechos.Rechazada;
        FechaResolucion = fechaResolucionUtc;
        Observaciones = observaciones.Trim();
    }

    /// <summary>
    /// Plazo legal orientativo: 10 días corridos para Acceso; 5 días hábiles (lunes a viernes) para Rectificación y Supresión.
    /// </summary>
    public DateTime CalcularFechaVencimientoLegal() =>
        CalcularVencimientoLegal(Tipo, FechaSolicitud);

    public static DateTime CalcularVencimientoLegal(string tipo, DateTime fechaSolicitudUtc)
    {
        if (string.Equals(tipo, TiposSolicitudDerechos.Acceso, StringComparison.OrdinalIgnoreCase))
            return fechaSolicitudUtc.AddDays(10);

        var cursor = fechaSolicitudUtc;
        var diasHabilesRestantes = 5;
        while (diasHabilesRestantes > 0)
        {
            cursor = cursor.AddDays(1);
            if (cursor.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                diasHabilesRestantes--;
        }

        return cursor;
    }

    private void AsegurarNoCerrada()
    {
        if (Estado is EstadosSolicitudDerechos.Resuelta or EstadosSolicitudDerechos.Rechazada)
            throw new InvalidOperationException($"La solicitud ya fue cerrada con estado '{Estado}'.");
    }
}
