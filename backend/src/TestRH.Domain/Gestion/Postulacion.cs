namespace TestRH.Domain.Gestion;

/// <summary>
/// Vínculo entre un candidato y un puesto en el esquema gestion (RF-02, ADR 0001).
/// De ella cuelgan las evaluaciones del esquema psicometria sin exponer la identidad.
/// </summary>
public class Postulacion
{
    public const string Registrada = "Registrada";
    public const string EnEvaluacion = "EnEvaluacion";
    public const string Evaluada = "Evaluada";
    public const string EnEntrevista = "EnEntrevista";
    public const string Cerrada = "Cerrada";

    public Guid Id { get; private set; }
    public Guid PuestoId { get; private set; }
    public Guid CandidatoId { get; private set; }
    public Guid ReclutadorId { get; private set; }
    public string Estado { get; private set; } = Registrada;
    public DateTime FechaAlta { get; private set; }

    private Postulacion() { }

    public static Postulacion Crear(Guid puestoId, Guid candidatoId, Guid reclutadorId, DateTime fechaAlta)
    {
        if (puestoId == Guid.Empty) throw new ArgumentException("El puesto es obligatorio.", nameof(puestoId));
        if (candidatoId == Guid.Empty) throw new ArgumentException("El candidato es obligatorio.", nameof(candidatoId));
        if (reclutadorId == Guid.Empty) throw new ArgumentException("El reclutador es obligatorio.", nameof(reclutadorId));

        return new Postulacion
        {
            Id = Guid.NewGuid(),
            PuestoId = puestoId,
            CandidatoId = candidatoId,
            ReclutadorId = reclutadorId,
            Estado = EnEvaluacion,
            FechaAlta = fechaAlta,
        };
    }

    public void MarcarEvaluada() => Estado = Evaluada;
}

/// <summary>
/// Consentimiento informado y aviso previo de uso de IA otorgado por el candidato (RNF-02).
/// </summary>
public class ConsentimientoInformado
{
    public const string VersionVigente = "1.0";

    public Guid Id { get; private set; }
    public Guid CandidatoId { get; private set; }
    public string VersionTexto { get; private set; } = VersionVigente;
    public bool AceptaTratamientoDatos { get; private set; }
    public bool AceptaUsoIA { get; private set; }
    public DateTime FechaHora { get; private set; }

    private ConsentimientoInformado() { }

    public static ConsentimientoInformado Registrar(
        Guid candidatoId,
        bool aceptaTratamientoDatos,
        bool aceptaUsoIA,
        DateTime fechaHora,
        string versionTexto = VersionVigente)
    {
        if (candidatoId == Guid.Empty) throw new ArgumentException("El candidato es obligatorio.", nameof(candidatoId));
        if (!aceptaTratamientoDatos || !aceptaUsoIA)
            throw new InvalidOperationException("El candidato debe aceptar el tratamiento de datos y el aviso de uso de IA antes de iniciar la evaluación.");

        return new ConsentimientoInformado
        {
            Id = Guid.NewGuid(),
            CandidatoId = candidatoId,
            VersionTexto = string.IsNullOrWhiteSpace(versionTexto) ? VersionVigente : versionTexto.Trim(),
            AceptaTratamientoDatos = aceptaTratamientoDatos,
            AceptaUsoIA = aceptaUsoIA,
            FechaHora = fechaHora,
        };
    }
}
