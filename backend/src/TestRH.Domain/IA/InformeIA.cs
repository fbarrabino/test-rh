namespace TestRH.Domain.IA;

/// <summary>
/// Informe de perfil redactado por la IA sobre una evaluación ya corregida (RF-09), en el esquema ia.
/// Se guarda solo si pasó el guardarraíl; cada generación agrega uno y vale el más reciente.
/// Contenido y GuiaEntrevista guardan el JSON del contrato C-7.
/// </summary>
public class InformeIA
{
    public Guid Id { get; private set; }
    public Guid EvaluacionId { get; private set; }
    public string Contenido { get; private set; } = "";
    public string GuiaEntrevista { get; private set; } = "";
    public string ModeloVersion { get; private set; } = "";
    public int DuracionMs { get; private set; }
    public DateTime FechaGeneracion { get; private set; }

    private InformeIA() { }

    public static InformeIA Crear(
        Guid evaluacionId, string contenido, string guiaEntrevista, string modeloVersion, int duracionMs, DateTime fechaGeneracion)
    {
        if (evaluacionId == Guid.Empty) throw new ArgumentException("La evaluación es obligatoria.", nameof(evaluacionId));
        if (string.IsNullOrWhiteSpace(contenido)) throw new ArgumentException("El contenido es obligatorio.", nameof(contenido));

        return new InformeIA
        {
            Id = Guid.NewGuid(),
            EvaluacionId = evaluacionId,
            Contenido = contenido,
            GuiaEntrevista = guiaEntrevista,
            ModeloVersion = modeloVersion,
            DuracionMs = duracionMs,
            FechaGeneracion = fechaGeneracion,
        };
    }
}
