using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.Persistencia;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Auditoria;
using TestRH.Domain.Gestion;

namespace TestRH.Application.Gestion;

public sealed record SolicitudDerechosDto(
    Guid Id,
    Guid CandidatoId,
    string Tipo,
    string Estado,
    DateTime FechaSolicitud,
    DateTime FechaVencimientoLegal,
    DateTime? FechaResolucion,
    string Observaciones);

public sealed record DatosRectificacionDto(
    string Nombre,
    string Apellido,
    string? TipoDocumento = null,
    string? NumeroDocumento = null,
    string? Telefono = null);

public sealed record CrearSolicitudDerechosRequest(
    string Tipo,
    string? Observaciones = null,
    DatosRectificacionDto? Rectificacion = null);

public sealed record ResolverSolicitudDerechosRequest(
    string Estado,
    string? Observaciones = null,
    DatosRectificacionDto? Rectificacion = null);

public sealed record ConsentimientoExportadoDto(
    Guid Id,
    string VersionTexto,
    bool AceptaTratamientoDatos,
    bool AceptaUsoIA,
    DateTime FechaHora);

public sealed record PostulacionExportadaDto(
    Guid PostulacionId,
    Guid PuestoId,
    string PuestoTitulo,
    string Estado,
    DateTime FechaAlta);

public sealed record EvaluacionExportadaDto(
    Guid EvaluacionId,
    Guid PostulacionId,
    string Estado,
    DateTime FechaAsignacion,
    DateTime? FechaEnvio);

public sealed record ExportacionDatosCandidatoDto(
    Guid CandidatoId,
    string Email,
    string? Nombre,
    string? Apellido,
    string? TipoDocumento,
    string? NumeroDocumento,
    string? Telefono,
    bool Anonimizado,
    DateTime FechaExportacion,
    IReadOnlyList<ConsentimientoExportadoDto> Consentimientos,
    IReadOnlyList<PostulacionExportadaDto> Postulaciones,
    IReadOnlyList<EvaluacionExportadaDto> Evaluaciones);

/// <summary>
/// Gestión de solicitudes de acceso, rectificación y supresión (anonimización) de datos personales
/// (GES-08, RF-15, RNF-02, ADR 0004).
/// </summary>
public sealed class DerechosDatosService(
    IGestionRepositorio repo,
    ICurrentUser currentUser,
    IAuditoriaRegistro auditoria,
    IEstadoEvaluacionLectura estadoEvaluaciones,
    IUnidadDeTrabajo uow,
    TimeProvider reloj)
{
    public async Task<PaginadoDto<SolicitudDerechosDto>> ListarSolicitudesAsync(
        int page = 1,
        int pageSize = 10,
        string? estado = null,
        string? tipo = null,
        CancellationToken ct = default)
    {
        var p = page < 1 ? 1 : page;
        var ps = pageSize is < 1 or > 100 ? 10 : pageSize;

        Guid? filtroCandidato = null;
        if (currentUser.Rol == Roles.Candidato)
        {
            var cand = await ResolverCandidatoActualAsync(ct);
            if (cand is null) return new PaginadoDto<SolicitudDerechosDto>([], 0, p, ps);
            filtroCandidato = cand.Id;
        }

        return await repo.ListarSolicitudesDerechosAsync(filtroCandidato, estado, tipo, p, ps, ct);
    }

    public async Task<ResultadoGestion<SolicitudDerechosDto>> CrearSolicitudAsync(
        CrearSolicitudDerechosRequest req,
        CancellationToken ct = default)
    {
        var candidato = await ResolverCandidatoActualAsync(ct);
        if (candidato is null || candidato.Anonimizado)
            return ResultadoGestion<SolicitudDerechosDto>.RecursoNoEncontrado();

        if (!TiposSolicitudDerechos.EsValido(req.Tipo))
            return ResultadoGestion<SolicitudDerechosDto>.Fallo("tipo", "El tipo de solicitud debe ser Acceso, Rectificacion o Supresion.");

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var solicitud = SolicitudDerechos.Crear(candidato.Id, req.Tipo.Trim(), ahora, req.Observaciones);

        await uow.EjecutarAsync(async ctUow =>
        {
            await repo.AgregarSolicitudDerechosAsync(solicitud, ctUow);
            await auditoria.RegistrarAsync(
                AccionesAuditoria.Creacion,
                nameof(SolicitudDerechos),
                solicitud.Id,
                $"Operacion=PresentacionSolicitudDerechos;Tipo={solicitud.Tipo}",
                ctUow);
        }, ct);

        return ResultadoGestion<SolicitudDerechosDto>.Ok(ADto(solicitud));
    }

    public async Task<ResultadoGestion<SolicitudDerechosDto>> ResolverSolicitudAsync(
        Guid id,
        ResolverSolicitudDerechosRequest req,
        CancellationToken ct = default)
    {
        var solicitud = await repo.ObtenerSolicitudDerechosAsync(id, ct);
        if (solicitud is null)
            return ResultadoGestion<SolicitudDerechosDto>.RecursoNoEncontrado();

        var estadoDestino = req.Estado?.Trim() ?? "";
        if (!EstadosSolicitudDerechos.Todos.Contains(estadoDestino, StringComparer.Ordinal))
            return ResultadoGestion<SolicitudDerechosDto>.Fallo("estado", $"El estado '{estadoDestino}' no es válido.");

        var ahora = reloj.GetUtcNow().UtcDateTime;

        try
        {
            if (estadoDestino == EstadosSolicitudDerechos.EnRevision)
            {
                await uow.EjecutarAsync(async ctUow =>
                {
                    solicitud.MarcarEnRevision(req.Observaciones);
                    await auditoria.RegistrarAsync(
                        AccionesAuditoria.Modificacion,
                        nameof(SolicitudDerechos),
                        solicitud.Id,
                        $"Operacion=SolicitudDerechosEnRevision;Tipo={solicitud.Tipo}",
                        ctUow);
                }, ct);

                return ResultadoGestion<SolicitudDerechosDto>.Ok(ADto(solicitud));
            }

            if (estadoDestino == EstadosSolicitudDerechos.Rechazada)
            {
                if (string.IsNullOrWhiteSpace(req.Observaciones))
                    return ResultadoGestion<SolicitudDerechosDto>.Fallo("observaciones", "Las observaciones son obligatorias al rechazar una solicitud.");

                await uow.EjecutarAsync(async ctUow =>
                {
                    solicitud.Rechazar(ahora, req.Observaciones);
                    await auditoria.RegistrarAsync(
                        AccionesAuditoria.Modificacion,
                        nameof(SolicitudDerechos),
                        solicitud.Id,
                        $"Operacion=SolicitudDerechosRechazada;Tipo={solicitud.Tipo}",
                        ctUow);
                }, ct);

                return ResultadoGestion<SolicitudDerechosDto>.Ok(ADto(solicitud));
            }

            if (estadoDestino == EstadosSolicitudDerechos.Resuelta)
            {
                var candidato = await repo.ObtenerCandidatoAsync(solicitud.CandidatoId, ct);
                if (candidato is null)
                    return ResultadoGestion<SolicitudDerechosDto>.RecursoNoEncontrado();

                if (solicitud.Tipo == TiposSolicitudDerechos.Rectificacion)
                {
                    if (req.Rectificacion is null)
                        return ResultadoGestion<SolicitudDerechosDto>.Fallo("rectificacion", "Debés indicar los datos rectificados del candidato.");

                    var r = req.Rectificacion;
                    if (!string.IsNullOrWhiteSpace(r.TipoDocumento) && !string.IsNullOrWhiteSpace(r.NumeroDocumento))
                    {
                        var tipoNorm = r.TipoDocumento.Trim().ToUpperInvariant();
                        var numNorm = r.NumeroDocumento.Trim();
                        if (await repo.ExisteDocumentoCandidatoAsync(tipoNorm, numNorm, candidato.Id, ct))
                            return ResultadoGestion<SolicitudDerechosDto>.Fallo("numeroDocumento", "Ya existe otro candidato con ese documento.");
                    }

                    await uow.EjecutarAsync(async ctUow =>
                    {
                        candidato.ActualizarDatos(r.Nombre, r.Apellido, r.TipoDocumento, r.NumeroDocumento, r.Telefono);
                        solicitud.Resolver(ahora, req.Observaciones ?? "Rectificación de datos personales aplicada.");
                        await auditoria.RegistrarAsync(
                            AccionesAuditoria.Modificacion,
                            nameof(Candidato),
                            candidato.Id,
                            "Operacion=RectificacionDatosPersonales",
                            ctUow);
                        await auditoria.RegistrarAsync(
                            AccionesAuditoria.Modificacion,
                            nameof(SolicitudDerechos),
                            solicitud.Id,
                            "Operacion=ResolucionSolicitudDerechos;Tipo=Rectificacion",
                            ctUow);
                    }, ct);

                    return ResultadoGestion<SolicitudDerechosDto>.Ok(ADto(solicitud));
                }

                if (solicitud.Tipo == TiposSolicitudDerechos.Supresion)
                {
                    await EjecutarSupresionTransaccionalAsync(candidato, solicitud, ahora, req.Observaciones, ct);
                    return ResultadoGestion<SolicitudDerechosDto>.Ok(ADto(solicitud));
                }

                // Acceso
                await uow.EjecutarAsync(async ctUow =>
                {
                    solicitud.Resolver(ahora, req.Observaciones ?? "Acceso y exportación de datos habilitados.");
                    await auditoria.RegistrarAsync(
                        AccionesAuditoria.Modificacion,
                        nameof(SolicitudDerechos),
                        solicitud.Id,
                        "Operacion=ResolucionSolicitudDerechos;Tipo=Acceso",
                        ctUow);
                }, ct);

                return ResultadoGestion<SolicitudDerechosDto>.Ok(ADto(solicitud));
            }

            return ResultadoGestion<SolicitudDerechosDto>.Fallo("estado", "No se puede volver la solicitud al estado Pendiente.");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ResultadoGestion<SolicitudDerechosDto>.Fallo("general", ex.Message);
        }
    }

    public async Task EjecutarSupresionTransaccionalAsync(
        Candidato candidato,
        SolicitudDerechos solicitud,
        DateTime fechaUtc,
        string? observaciones,
        CancellationToken ct = default,
        Func<CancellationToken, Task>? ganchoAntesDeGuardar = null)
    {
        await uow.EjecutarAsync(async ctUow =>
        {
            candidato.Anonimizar(fechaUtc);
            await repo.AnonimizarUsuarioDeCandidatoAsync(candidato.UsuarioId, candidato.Id, ctUow);
            solicitud.Resolver(fechaUtc, observaciones ?? "Identidad suprimida por anonimización conforme a ADR 0004.");

            await auditoria.RegistrarAsync(
                AccionesAuditoria.Anonimizacion,
                nameof(Candidato),
                candidato.Id,
                "Operacion=SupresionPorAnonimizacion;EsquemasPreservados=psicometria,ia,auditoria",
                ctUow);

            await auditoria.RegistrarAsync(
                AccionesAuditoria.Modificacion,
                nameof(SolicitudDerechos),
                solicitud.Id,
                "Operacion=ResolucionSolicitudDerechos;Tipo=Supresion",
                ctUow);

            if (ganchoAntesDeGuardar is not null)
                await ganchoAntesDeGuardar(ctUow);
        }, ct);
    }

    public async Task<ResultadoGestion<ExportacionDatosCandidatoDto>> ExportarMisDatosAsync(CancellationToken ct = default)
    {
        var candidato = await ResolverCandidatoActualAsync(ct);
        if (candidato is null)
            return ResultadoGestion<ExportacionDatosCandidatoDto>.RecursoNoEncontrado();

        var dtoCand = await repo.ObtenerCandidatoDtoAsync(candidato.Id, ct);
        if (dtoCand is null)
            return ResultadoGestion<ExportacionDatosCandidatoDto>.RecursoNoEncontrado();

        var consentimientos = await repo.ListarConsentimientosDeCandidatoAsync(candidato.Id, ct);
        var postulaciones = await repo.ListarPostulacionesAsync(null, null, candidato.Id, null, null, 1, 100, ct);

        var evaluaciones = new List<EvaluacionExportadaDto>();
        foreach (var post in postulaciones.Items)
        {
            var evalsPost = await estadoEvaluaciones.ObtenerPorPostulacionAsync(post.Id, ct);
            foreach (var ev in evalsPost)
            {
                evaluaciones.Add(new EvaluacionExportadaDto(
                    ev.EvaluacionId,
                    ev.PostulacionId,
                    ev.Estado,
                    ev.FechaAsignacion,
                    ev.FechaEnvio));
            }
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        await auditoria.RegistrarAsync(
            AccionesAuditoria.Consulta,
            nameof(Candidato),
            candidato.Id,
            "Operacion=ExportacionDatosPersonalesTitular",
            ct);

        return ResultadoGestion<ExportacionDatosCandidatoDto>.Ok(new ExportacionDatosCandidatoDto(
            dtoCand.Id,
            dtoCand.Email,
            dtoCand.Nombre,
            dtoCand.Apellido,
            dtoCand.TipoDocumento,
            dtoCand.NumeroDocumento,
            dtoCand.Telefono,
            dtoCand.Anonimizado,
            ahora,
            consentimientos,
            postulaciones.Items
                .Select(p => new PostulacionExportadaDto(p.Id, p.PuestoId, p.PuestoTitulo, p.Estado, p.FechaAlta))
                .ToList(),
            evaluaciones));
    }

    private async Task<Candidato?> ResolverCandidatoActualAsync(CancellationToken ct)
    {
        if (currentUser.CandidatoId is { } candId && candId != Guid.Empty)
        {
            var porId = await repo.ObtenerCandidatoAsync(candId, ct);
            if (porId is not null) return porId;
        }

        if (currentUser.UsuarioId is { } uid && uid != Guid.Empty)
        {
            var porUsuario = await repo.ObtenerCandidatoPorUsuarioAsync(uid, ct);
            if (porUsuario is not null) return porUsuario;
        }

        return null;
    }

    private static SolicitudDerechosDto ADto(SolicitudDerechos s) =>
        new(
            s.Id,
            s.CandidatoId,
            s.Tipo,
            s.Estado,
            s.FechaSolicitud,
            s.CalcularFechaVencimientoLegal(),
            s.FechaResolucion,
            s.Observaciones);
}
