namespace TestRH.Domain.IA;

/// <summary>
/// Una llamada al proveedor de IA, o un intento bloqueado antes de salir (RF-10), en el esquema ia.
/// Solo metadatos: nunca el contenido enviado ni el recibido (ADR 0007, punto 7).
/// </summary>
public class SolicitudIA
{
    public Guid Id { get; private set; }
    public Guid EvaluacionId { get; private set; }
    public DateTime FechaHora { get; private set; }
    public string Resultado { get; private set; } = "";
    public string ModeloVersion { get; private set; } = "";
    public int DuracionMs { get; private set; }

    private SolicitudIA() { }

    public static SolicitudIA Registrar(Guid id, Guid evaluacionId, DateTime fechaHora, string resultado, string modeloVersion, int duracionMs)
    {
        if (id == Guid.Empty) throw new ArgumentException("El id del intento es obligatorio.", nameof(id));
        if (evaluacionId == Guid.Empty) throw new ArgumentException("La evaluación es obligatoria.", nameof(evaluacionId));
        if (string.IsNullOrWhiteSpace(resultado)) throw new ArgumentException("El resultado es obligatorio.", nameof(resultado));

        return new SolicitudIA
        {
            Id = id,
            EvaluacionId = evaluacionId,
            FechaHora = fechaHora,
            Resultado = resultado,
            ModeloVersion = modeloVersion,
            DuracionMs = duracionMs,
        };
    }
}
