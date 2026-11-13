namespace TestRH.Domain.IA;

/// <summary>
/// Una llamada al proveedor de IA, o un intento bloqueado antes de salir (RF-10), en el esquema ia.
/// Solo metadatos: nunca el contenido enviado ni el recibido (ADR 0007, punto 7).
/// Tipo distingue informe de perfil y reporte devolutivo, para que el fallo de uno no cambie el estado del otro.
/// </summary>
public class SolicitudIA
{
    public Guid Id { get; private set; }
    public Guid EvaluacionId { get; private set; }
    public string Tipo { get; private set; } = "";
    public DateTime FechaHora { get; private set; }
    public string Resultado { get; private set; } = "";
    public string ModeloVersion { get; private set; } = "";
    public int DuracionMs { get; private set; }

    private SolicitudIA() { }

    public static SolicitudIA Registrar(
        Guid id, Guid evaluacionId, string tipo, DateTime fechaHora, string resultado, string modeloVersion, int duracionMs)
    {
        if (id == Guid.Empty) throw new ArgumentException("El id del intento es obligatorio.", nameof(id));
        if (evaluacionId == Guid.Empty) throw new ArgumentException("La evaluación es obligatoria.", nameof(evaluacionId));
        if (string.IsNullOrWhiteSpace(tipo)) throw new ArgumentException("El tipo es obligatorio.", nameof(tipo));
        if (string.IsNullOrWhiteSpace(resultado)) throw new ArgumentException("El resultado es obligatorio.", nameof(resultado));

        return new SolicitudIA
        {
            Id = id,
            EvaluacionId = evaluacionId,
            Tipo = tipo,
            FechaHora = fechaHora,
            Resultado = resultado,
            ModeloVersion = modeloVersion,
            DuracionMs = duracionMs,
        };
    }
}
