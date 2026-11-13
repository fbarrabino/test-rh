namespace TestRH.Domain.IA;

/// <summary>
/// Reporte devolutivo de autoconocimiento para el candidato (RF-11), en el esquema ia.
/// Se guarda solo si pasó el guardarraíl; cada generación agrega uno y vale el más reciente.
/// Llega al candidato solo después de la revisión profesional (D-16). Contenido guarda el JSON del contrato C-7.
/// </summary>
public class ReporteDevolutivo
{
    public Guid Id { get; private set; }
    public Guid EvaluacionId { get; private set; }
    public string Contenido { get; private set; } = "";
    public DateTime FechaGeneracion { get; private set; }
    public bool RevisadoPorProfesional { get; private set; }

    private ReporteDevolutivo() { }

    public static ReporteDevolutivo Crear(Guid id, Guid evaluacionId, string contenido, DateTime fechaGeneracion)
    {
        if (id == Guid.Empty) throw new ArgumentException("El id del reporte es obligatorio.", nameof(id));
        if (evaluacionId == Guid.Empty) throw new ArgumentException("La evaluación es obligatoria.", nameof(evaluacionId));
        if (string.IsNullOrWhiteSpace(contenido)) throw new ArgumentException("El contenido es obligatorio.", nameof(contenido));

        return new ReporteDevolutivo
        {
            Id = id,
            EvaluacionId = evaluacionId,
            Contenido = contenido,
            FechaGeneracion = fechaGeneracion,
        };
    }

    public void MarcarRevisado() => RevisadoPorProfesional = true;
}
