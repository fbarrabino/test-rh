namespace TestRH.Domain.Gestion;

public static class ModalidadesReunion
{
    public const string Presencial = "Presencial";
    public const string Virtual = "Virtual";

    public static readonly IReadOnlyList<string> Todas = [Presencial, Virtual];

    public static bool EsValida(string? modalidad) =>
        !string.IsNullOrWhiteSpace(modalidad) && Todas.Contains(modalidad.Trim(), StringComparer.Ordinal);
}

public static class EstadosReunion
{
    public const string Programada = "Programada";
    public const string Reprogramada = "Reprogramada";
    public const string Realizada = "Realizada";
    public const string Cancelada = "Cancelada";

    public static readonly IReadOnlyList<string> Todos = [Programada, Reprogramada, Realizada, Cancelada];
}

/// <summary>
/// Evento de dominio del ciclo de vida de una reunión (patrón Observer, RF-12, GES-09).
/// </summary>
public abstract record EventoReunion(
    Guid ReunionId,
    Guid PostulacionId,
    DateTime FechaHora,
    string Modalidad,
    string Estado,
    IReadOnlyList<Guid> ParticipantesUsuarioIds);

public sealed record ReunionCreada(
    Guid ReunionId,
    Guid PostulacionId,
    DateTime FechaHora,
    string Modalidad,
    IReadOnlyList<Guid> ParticipantesUsuarioIds)
    : EventoReunion(ReunionId, PostulacionId, FechaHora, Modalidad, EstadosReunion.Programada, ParticipantesUsuarioIds);

public sealed record ReunionModificada(
    Guid ReunionId,
    Guid PostulacionId,
    DateTime FechaHora,
    string Modalidad,
    IReadOnlyList<Guid> ParticipantesUsuarioIds)
    : EventoReunion(ReunionId, PostulacionId, FechaHora, Modalidad, EstadosReunion.Reprogramada, ParticipantesUsuarioIds);

public sealed record ReunionCancelada(
    Guid ReunionId,
    Guid PostulacionId,
    DateTime FechaHora,
    string Modalidad,
    IReadOnlyList<Guid> ParticipantesUsuarioIds)
    : EventoReunion(ReunionId, PostulacionId, FechaHora, Modalidad, EstadosReunion.Cancelada, ParticipantesUsuarioIds);

/// <summary>
/// Reunión asociada a una postulación entre reclutador y candidato (esquema <c>gestion</c>, RF-12, GES-09).
/// </summary>
public sealed class Reunion
{
    private readonly List<ReunionParticipante> participantes = [];

    private Reunion() { }

    public Guid Id { get; private set; }
    public Guid PostulacionId { get; private set; }
    public DateTime FechaHora { get; private set; }
    public string Modalidad { get; private set; } = ModalidadesReunion.Virtual;
    public string Estado { get; private set; } = EstadosReunion.Programada;

    public IReadOnlyList<ReunionParticipante> Participantes => participantes;

    public static (Reunion Reunion, ReunionCreada Evento) Programar(
        Guid postulacionId,
        DateTime fechaHoraUtc,
        string modalidad,
        IEnumerable<Guid> participantesUsuarioIds,
        Guid? id = null)
    {
        if (postulacionId == Guid.Empty)
            throw new ArgumentException("La postulación es obligatoria.", nameof(postulacionId));
        if (!ModalidadesReunion.EsValida(modalidad))
            throw new ArgumentException($"La modalidad '{modalidad}' no es válida. Valores admitidos: Presencial, Virtual.", nameof(modalidad));

        var usuarios = (participantesUsuarioIds ?? [])
            .Where(u => u != Guid.Empty)
            .Distinct()
            .ToList();

        if (usuarios.Count == 0)
            throw new ArgumentException("La reunión debe tener al menos un usuario participante.", nameof(participantesUsuarioIds));

        var reunionId = id ?? Guid.NewGuid();
        var modNorm = modalidad.Trim();
        var reunion = new Reunion
        {
            Id = reunionId,
            PostulacionId = postulacionId,
            FechaHora = fechaHoraUtc,
            Modalidad = modNorm,
            Estado = EstadosReunion.Programada,
        };

        foreach (var uid in usuarios)
        {
            reunion.participantes.Add(new ReunionParticipante(reunionId, uid));
        }

        var evento = new ReunionCreada(reunionId, postulacionId, fechaHoraUtc, modNorm, usuarios);
        return (reunion, evento);
    }

    public ReunionModificada Reprogramar(DateTime nuevaFechaHoraUtc, string nuevaModalidad)
    {
        if (Estado == EstadosReunion.Cancelada)
            throw new InvalidOperationException("No se puede reprogramar una reunión cancelada.");
        if (!ModalidadesReunion.EsValida(nuevaModalidad))
            throw new ArgumentException($"La modalidad '{nuevaModalidad}' no es válida.", nameof(nuevaModalidad));

        FechaHora = nuevaFechaHoraUtc;
        Modalidad = nuevaModalidad.Trim();
        Estado = EstadosReunion.Reprogramada;

        return new ReunionModificada(
            Id,
            PostulacionId,
            FechaHora,
            Modalidad,
            participantes.Select(p => p.UsuarioId).ToList());
    }

    public ReunionCancelada Cancelar()
    {
        if (Estado == EstadosReunion.Cancelada)
            throw new InvalidOperationException("La reunión ya se encuentra cancelada.");

        Estado = EstadosReunion.Cancelada;
        return new ReunionCancelada(
            Id,
            PostulacionId,
            FechaHora,
            Modalidad,
            participantes.Select(p => p.UsuarioId).ToList());
    }
}

/// <summary>
/// Usuario que participa de una reunión (PK compuesta <c>(ReunionId, UsuarioId)</c>, RF-12).
/// </summary>
public sealed class ReunionParticipante
{
    private ReunionParticipante() { }

    public ReunionParticipante(Guid reunionId, Guid usuarioId)
    {
        if (reunionId == Guid.Empty) throw new ArgumentException("La reunión es obligatoria.", nameof(reunionId));
        if (usuarioId == Guid.Empty) throw new ArgumentException("El usuario es obligatorio.", nameof(usuarioId));

        ReunionId = reunionId;
        UsuarioId = usuarioId;
    }

    public Guid ReunionId { get; private set; }
    public Guid UsuarioId { get; private set; }
}
