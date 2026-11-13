using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.IA;
using TestRH.Application.Persistencia;
using TestRH.Domain;
using TestRH.Domain.Auditoria;
using TestRH.Domain.Gestion;

namespace TestRH.Application.Gestion;

/// <summary>
/// Contrato genérico del patrón Observer para eventos de dominio (RF-12, GES-09).
/// </summary>
public interface IObservadorEvento<in TEvento>
    where TEvento : EventoReunion
{
    Task ManejarAsync(TEvento evento, CancellationToken ct = default);
}

/// <summary>
/// Observador de eventos del ciclo de vida de una reunión (<see cref="ReunionCreada"/>, <see cref="ReunionModificada"/>, <see cref="ReunionCancelada"/>).
/// </summary>
public interface IObservadorReunion : IObservadorEvento<EventoReunion>;

/// <summary>
/// Publicador de eventos de reunión (Observer). Despacha el evento a todos los suscriptores registrados
/// después de confirmar la transacción, aislando los fallos individuales para no revertir la operación.
/// </summary>
public sealed class PublicadorEventosReunion(
    IEnumerable<IObservadorReunion> observadores,
    Action<Exception, EventoReunion>? alFallarObservador = null)
{
    public async Task PublicarAsync(EventoReunion evento, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(evento);

        foreach (var observador in observadores)
        {
            try
            {
                await observador.ManejarAsync(evento, ct);
            }
            catch (Exception ex)
            {
                // Un fallo en un suscriptor (ej. SMTP caído) no revierte la reunión ni detiene a los demás observadores.
                alFallarObservador?.Invoke(ex, evento);
            }
        }
    }
}

public sealed record ReunionDto(
    Guid Id,
    Guid PostulacionId,
    string PuestoTitulo,
    string CandidatoNombreCompleto,
    DateTime FechaHora,
    string Modalidad,
    string Estado,
    IReadOnlyList<Guid> ParticipantesUsuarioIds);

public sealed record CrearReunionRequest(
    Guid PostulacionId,
    DateTime FechaHora,
    string Modalidad);

public sealed record EditarReunionRequest(
    DateTime FechaHora,
    string Modalidad);

/// <summary>
/// Servicio de aplicación para agendar, reprogramar, cancelar y consultar reuniones (GES-09, RF-12).
/// </summary>
public sealed class ReunionesService(
    IGestionRepositorio repo,
    ICurrentUser currentUser,
    IAuditoriaRegistro auditoria,
    IUnidadDeTrabajo uow,
    PublicadorEventosReunion publicador)
{
    public async Task<ResultadoGestion<IReadOnlyList<ReunionDto>>> ListarAsync(
        Guid? postulacionId = null,
        CancellationToken ct = default)
    {
        if (postulacionId is { } pid && pid != Guid.Empty)
        {
            var lectura = await repo.ObtenerPostulacionLecturaAsync(pid, ct);
            if (lectura is null || !PuedeAccederAPostulacion(lectura))
                return ResultadoGestion<IReadOnlyList<ReunionDto>>.RecursoNoEncontrado();

            var porPostulacion = await repo.ListarReunionesAsync(null, null, null, pid, ct);
            return ResultadoGestion<IReadOnlyList<ReunionDto>>.Ok(porPostulacion);
        }

        if (currentUser.Rol == Roles.Candidato)
        {
            var cand = await ResolverCandidatoActualAsync(ct);
            if (cand is null) return ResultadoGestion<IReadOnlyList<ReunionDto>>.Ok([]);
            var deCandidato = await repo.ListarReunionesAsync(null, null, cand.Id, null, ct);
            return ResultadoGestion<IReadOnlyList<ReunionDto>>.Ok(deCandidato);
        }

        Guid? filtroEmpresa = currentUser.Rol == Roles.Administrador ? null : currentUser.EmpresaId;
        Guid? filtroReclutador = currentUser.Rol == Roles.Administrador || filtroEmpresa is not null
            ? null
            : (currentUser.ReclutadorId ?? currentUser.UsuarioId);

        var lista = await repo.ListarReunionesAsync(filtroEmpresa, filtroReclutador, null, null, ct);
        return ResultadoGestion<IReadOnlyList<ReunionDto>>.Ok(lista);
    }

    public async Task<ResultadoGestion<ReunionDto>> CrearAsync(CrearReunionRequest req, CancellationToken ct = default)
    {
        if (req.PostulacionId == Guid.Empty)
            return ResultadoGestion<ReunionDto>.Fallo("postulacionId", "La postulación es obligatoria.");
        if (!ModalidadesReunion.EsValida(req.Modalidad))
            return ResultadoGestion<ReunionDto>.Fallo("modalidad", "La modalidad debe ser Presencial o Virtual.");

        var lectura = await repo.ObtenerPostulacionLecturaAsync(req.PostulacionId, ct);
        if (lectura is null || !PuedeAccederAPostulacion(lectura))
            return ResultadoGestion<ReunionDto>.RecursoNoEncontrado();

        var candidato = await repo.ObtenerCandidatoAsync(lectura.CandidatoId, ct);
        if (candidato is null || candidato.Anonimizado)
            return ResultadoGestion<ReunionDto>.Fallo("postulacionId", "No se pueden programar reuniones para un candidato anonimizado.");

        var participantes = new List<Guid> { candidato.UsuarioId };
        if (currentUser.UsuarioId is { } uid && uid != Guid.Empty)
            participantes.Add(uid);

        var rec = await repo.ObtenerReclutadorAsync(lectura.ReclutadorId, ct);
        if (rec is not null) participantes.Add(rec.UsuarioId);

        var (reunion, evento) = Reunion.Programar(req.PostulacionId, req.FechaHora, req.Modalidad, participantes);

        await uow.EjecutarAsync(async ctUow =>
        {
            await repo.AgregarReunionAsync(reunion, ctUow);
            await auditoria.RegistrarAsync(
                AccionesAuditoria.Creacion,
                nameof(Reunion),
                reunion.Id,
                $"Operacion=ProgramacionReunion;Modalidad={reunion.Modalidad}",
                ctUow);
        }, ct);

        await publicador.PublicarAsync(evento, ct);

        var dto = await repo.ObtenerReunionDtoAsync(reunion.Id, ct);
        return ResultadoGestion<ReunionDto>.Ok(dto!);
    }

    public async Task<ResultadoGestion<ReunionDto>> ReprogramarAsync(
        Guid id,
        EditarReunionRequest req,
        CancellationToken ct = default)
    {
        var reunion = await repo.ObtenerReunionConParticipantesAsync(id, ct);
        if (reunion is null)
            return ResultadoGestion<ReunionDto>.RecursoNoEncontrado();

        var lectura = await repo.ObtenerPostulacionLecturaAsync(reunion.PostulacionId, ct);
        if (lectura is null || !PuedeAccederAPostulacion(lectura))
            return ResultadoGestion<ReunionDto>.RecursoNoEncontrado();

        ReunionModificada? evento = null;
        try
        {
            await uow.EjecutarAsync(async ctUow =>
            {
                evento = reunion.Reprogramar(req.FechaHora, req.Modalidad);
                await auditoria.RegistrarAsync(
                    AccionesAuditoria.Modificacion,
                    nameof(Reunion),
                    reunion.Id,
                    $"Operacion=ReprogramacionReunion;Modalidad={reunion.Modalidad}",
                    ctUow);
            }, ct);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ResultadoGestion<ReunionDto>.Fallo("general", ex.Message);
        }

        await publicador.PublicarAsync(evento!, ct);

        var dto = await repo.ObtenerReunionDtoAsync(reunion.Id, ct);
        return ResultadoGestion<ReunionDto>.Ok(dto!);
    }

    public async Task<ResultadoGestion<ReunionDto>> CancelarAsync(Guid id, CancellationToken ct = default)
    {
        var reunion = await repo.ObtenerReunionConParticipantesAsync(id, ct);
        if (reunion is null)
            return ResultadoGestion<ReunionDto>.RecursoNoEncontrado();

        var lectura = await repo.ObtenerPostulacionLecturaAsync(reunion.PostulacionId, ct);
        if (lectura is null || !PuedeAccederAPostulacion(lectura))
            return ResultadoGestion<ReunionDto>.RecursoNoEncontrado();

        ReunionCancelada? evento = null;
        try
        {
            await uow.EjecutarAsync(async ctUow =>
            {
                evento = reunion.Cancelar();
                await auditoria.RegistrarAsync(
                    AccionesAuditoria.Modificacion,
                    nameof(Reunion),
                    reunion.Id,
                    "Operacion=CancelacionReunion",
                    ctUow);
            }, ct);
        }
        catch (InvalidOperationException ex)
        {
            return ResultadoGestion<ReunionDto>.Fallo("estado", ex.Message);
        }

        await publicador.PublicarAsync(evento!, ct);

        var dto = await repo.ObtenerReunionDtoAsync(reunion.Id, ct);
        return ResultadoGestion<ReunionDto>.Ok(dto!);
    }

    private bool PuedeAccederAPostulacion(PostulacionLecturaDto postulacion)
    {
        if (currentUser.Rol == Roles.Administrador) return true;
        if (currentUser.Rol == Roles.Candidato)
            return currentUser.CandidatoId is not null && currentUser.CandidatoId == postulacion.CandidatoId;
        if (postulacion.EmpresaId is { } empId && empId != Guid.Empty)
            return currentUser.EmpresaId == empId;
        return currentUser.ReclutadorId == postulacion.ReclutadorId || currentUser.UsuarioId == postulacion.ReclutadorId;
    }

    private async Task<Candidato?> ResolverCandidatoActualAsync(CancellationToken ct)
    {
        if (currentUser.CandidatoId is { } candId && candId != Guid.Empty)
            return await repo.ObtenerCandidatoAsync(candId, ct);
        if (currentUser.UsuarioId is { } uid && uid != Guid.Empty)
            return await repo.ObtenerCandidatoPorUsuarioAsync(uid, ct);
        return null;
    }
}
