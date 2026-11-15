using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.Gestion;
using TestRH.Application.IA;
using TestRH.Application.Persistencia;
using TestRH.Domain.Gestion;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Psicometria;

/// <summary>
/// Flujo de asignación, rendición con retoma, consentimiento, corrección atómica y validez
/// (RF-04, RF-05, RF-07, EVA-04, EVA-05, C-10).
/// </summary>
public sealed class EvaluacionService(
    IPsicometriaRepositorio repo,
    ICorrectorFactory correctorFactory,
    IUnidadDeTrabajo unidadDeTrabajo,
    IAuditoriaRegistro auditoria,
    ServicioValidez validez,
    TimeProvider reloj,
    IConsentimientoVerificador? consentimientoVerificador = null,
    ICurrentUser? currentUser = null,
    IPostulacionLectura? postulacionLectura = null,
    ServicioPerfil? servicioPerfil = null) : IEstadoEvaluacionLectura
{
    /// <summary>Acción que queda en auditoría (C-5) al confirmar el envío definitivo.</summary>
    public const string AccionEnvioDefinitivo = "EvaluacionEnviadaYCorregida";

    /// <summary>Acompaña los resultados de validez: el sistema señala, decide el profesional (RF-07).</summary>
    public const string AvisoValidez =
        "Las marcas señalan aspectos del protocolo para revisión profesional. No son un veredicto: la decisión es del reclutador.";

    public const string TextoConsentimientoVigente =
        "Autorizo el tratamiento confidencial de mis respuestas con fines de evaluación laboral y tomo conocimiento de que los puntajes numéricos serán procesados de forma estrictamente anonimizada (sin nombre, documento ni correo) por un asistente de inteligencia artificial como apoyo descriptivo para el profesional reclutador.";

    /// <summary>
    /// Candidatos que el usuario puede asignar (D-06, EVA-04). El Administrador ve todos; el reclutador, solo los que tienen
    /// al menos una postulación visible para él (suya o de su empresa). Un candidato sin postulación se suma desde Gestión
    /// (alta de candidato con postulación) o se autodesbloquea por código.
    /// </summary>
    public async Task<IReadOnlyList<CandidatoAsignableDto>> ListarCandidatosAsignablesAsync(
        Guid usuarioId,
        bool esAdministrador,
        CancellationToken ct = default)
    {
        var candidatos = await repo.ListarCandidatosAsignablesAsync(ct);
        if (esAdministrador) return candidatos;

        var visibles = new List<CandidatoAsignableDto>();
        foreach (var candidato in candidatos)
        {
            foreach (var postulacion in await repo.ListarPostulacionesDeCandidatoAsync(candidato.Id, ct))
            {
                if (await PuedeVerPostulacionAsync(postulacion, usuarioId, esAdministrador: false, ct))
                {
                    visibles.Add(candidato);
                    break;
                }
            }
        }

        return visibles;
    }

    /// <summary>
    /// Asigna una batería, o un cuestionario suelto, a un candidato (RF-04, EVA-04).
    /// Con <c>PostulacionId</c>: la postulación tiene que ser del candidato y visible para quien asigna (si no, devuelve null
    /// y el controlador responde 404), y la batería tiene que ser del mismo puesto. Sin <c>PostulacionId</c>: usa la
    /// postulación del puesto de la batería y nunca reutiliza una ajena. En los dos casos, un puesto real tiene que estar
    /// activo y, si se crea la postulación, ser de la empresa de quien asigna (C-2).
    /// </summary>
    public async Task<ResultadoOperacion<EvaluacionResumenReclutadorDto>?> AsignarAsync(
        Guid reclutadorUsuarioId,
        bool esAdministrador,
        AsignarEvaluacionRequest req,
        CancellationToken ct = default)
    {
        if (req.CandidatoId == Guid.Empty)
            return ResultadoOperacion<EvaluacionResumenReclutadorDto>.Fallo("Debés seleccionar un candidato.");

        var candidato = await repo.ObtenerCandidatoPorIdAsync(req.CandidatoId, ct);
        if (candidato is null)
            return ResultadoOperacion<EvaluacionResumenReclutadorDto>.Fallo("El candidato seleccionado no existe.");

        // La postulación elegida se valida primero: una ajena responde igual que una inexistente (404).
        Postulacion? postulacionElegida = null;
        if (req.PostulacionId is { } pid && pid != Guid.Empty)
        {
            postulacionElegida = await repo.ObtenerPostulacionAsync(pid, ct);
            if (postulacionElegida is null ||
                postulacionElegida.CandidatoId != candidato.Id ||
                !await PuedeVerPostulacionAsync(postulacionElegida, reclutadorUsuarioId, esAdministrador, ct))
            {
                return null;
            }
        }

        Bateria? bateria;
        if (req.BateriaId is { } batId && batId != Guid.Empty)
        {
            bateria = await repo.ObtenerBateriaAsync(batId, ct);
            if (bateria is null || !bateria.Activa)
                return ResultadoOperacion<EvaluacionResumenReclutadorDto>.Fallo("La batería seleccionada no existe o está inactiva.");

            if (postulacionElegida is not null && bateria.PuestoId != postulacionElegida.PuestoId)
                return ResultadoOperacion<EvaluacionResumenReclutadorDto>.Fallo("La batería no corresponde al puesto de la postulación.");
        }
        else if (req.InstrumentoId is { } instId && instId != Guid.Empty)
        {
            var instrumento = await repo.ObtenerInstrumentoCompletoAsync(instId, ct);
            if (instrumento is null || !instrumento.Activo)
                return ResultadoOperacion<EvaluacionResumenReclutadorDto>.Fallo("El cuestionario seleccionado no existe o está inactivo.");

            // Un cuestionario suelto viaja en una batería de un solo instrumento del puesto que corresponde.
            var puestoBateria = postulacionElegida?.PuestoId ?? Bateria.PuestoGeneralId;
            var existentes = await repo.ListarBateriasAsync(ct);
            bateria = existentes.FirstOrDefault(b =>
                b.Activa &&
                b.PuestoId == puestoBateria &&
                b.Instrumentos.Count == 1 &&
                b.Instrumentos[0].InstrumentoId == instId);

            if (bateria is null)
            {
                bateria = Bateria.Crear(instrumento.Nombre, puestoBateria);
                bateria.AgregarInstrumento(instrumento, 1);
                await repo.AgregarBateriaAsync(bateria, ct);
            }
        }
        else
        {
            return ResultadoOperacion<EvaluacionResumenReclutadorDto>.Fallo("Debés indicar un cuestionario o una batería para asignar.");
        }

        var idsInstrumentos = bateria.Instrumentos.Select(i => i.InstrumentoId).ToList();
        var instrumentos = await repo.ObtenerInstrumentosCompletosAsync(idsInstrumentos, ct);
        if (instrumentos.Count != idsInstrumentos.Count || instrumentos.Any(i => !i.Activo))
            return ResultadoOperacion<EvaluacionResumenReclutadorDto>.Fallo("La batería contiene instrumentos inactivos o inexistentes.");

        var ahora = reloj.GetUtcNow().UtcDateTime;
        Postulacion postulacion;
        if (postulacionElegida is not null)
        {
            if (!await PuestoDisponibleAsync(postulacionElegida.PuestoId, exigirEmpresaPropia: false, esAdministrador, ct))
                return ResultadoOperacion<EvaluacionResumenReclutadorDto>.Fallo("El puesto de la postulación no está activo.");
            postulacion = postulacionElegida;
        }
        else
        {
            var existente = (await repo.ListarPostulacionesDeCandidatoAsync(candidato.Id, ct))
                .FirstOrDefault(p => p.PuestoId == bateria.PuestoId);

            if (existente is not null)
            {
                // Sin postulación compartida: la de otro reclutador u otra empresa no se usa.
                if (!await PuedeVerPostulacionAsync(existente, reclutadorUsuarioId, esAdministrador, ct))
                {
                    return ResultadoOperacion<EvaluacionResumenReclutadorDto>.Fallo(
                        "El candidato ya tiene una postulación para ese puesto a cargo de otro reclutador. Asigná la evaluación desde una postulación tuya o de tu empresa.");
                }

                postulacion = existente;
            }
            else
            {
                if (!await PuestoDisponibleAsync(bateria.PuestoId, exigirEmpresaPropia: true, esAdministrador, ct))
                    return ResultadoOperacion<EvaluacionResumenReclutadorDto>.Fallo("La batería pertenece a un puesto inactivo o de otra empresa.");

                postulacion = await repo.ObtenerOCrearPostulacionAsync(
                    bateria.PuestoId,
                    candidato.Id,
                    currentUser?.ReclutadorId is { } recId && recId != Guid.Empty ? recId : reclutadorUsuarioId,
                    ahora,
                    ct);
            }
        }

        var snapshotVersiones = bateria.Instrumentos
            .Select(bi => (bi.InstrumentoId, bi.Orden))
            .ToList();

        var evaluacion = Evaluacion.Asignar(postulacion.Id, bateria.Id, snapshotVersiones, ahora);
        await repo.AgregarEvaluacionAsync(evaluacion, ct);
        await repo.GuardarCambiosAsync(ct);

        var candidatos = await repo.ListarCandidatosAsignablesAsync(ct);
        var infoCandidato = candidatos.FirstOrDefault(c => c.Id == candidato.Id);
        var mapaInst = instrumentos.ToDictionary(i => i.Id);

        return ResultadoOperacion<EvaluacionResumenReclutadorDto>.Ok(
            AResumenReclutador(evaluacion, postulacion, infoCandidato, bateria, mapaInst));
    }

    /// <summary>
    /// El Administrador ve todas; el reclutador, las de postulaciones propias (por UsuarioId o ReclutadorId) o de su
    /// empresa (C-2). Una autodesbloqueada es de la empresa dueña del puesto de la batería; sin puesto real, solo la ve
    /// el Administrador.
    /// </summary>
    public async Task<IReadOnlyList<EvaluacionResumenReclutadorDto>> ListarParaReclutadorAsync(
        Guid usuarioId,
        bool esAdministrador,
        CancellationToken ct = default,
        Guid? candidatoId = null)
    {
        var evaluaciones = await repo.ListarEvaluacionesCompletasAsync(ct);
        if (evaluaciones.Count == 0) return [];

        var baterias = (await repo.ListarBateriasAsync(ct)).ToDictionary(b => b.Id);
        var instrumentos = (await repo.ListarInstrumentosAsync(ct)).ToDictionary(i => i.Id);
        var candidatos = (await repo.ListarCandidatosAsignablesAsync(ct)).ToDictionary(c => c.Id);

        var resultado = new List<EvaluacionResumenReclutadorDto>(evaluaciones.Count);
        foreach (var ev in evaluaciones.OrderByDescending(e => e.FechaAsignacion))
        {
            var postulacion = await repo.ObtenerPostulacionAsync(ev.PostulacionId, ct);
            if (postulacion is null) continue;
            if (candidatoId is { } cid && cid != Guid.Empty && postulacion.CandidatoId != cid)
                continue;

            candidatos.TryGetValue(postulacion.CandidatoId, out var cand);
            if (!await PuedeAccederReclutadorAsync(ev, postulacion, usuarioId, esAdministrador, ct))
                continue;

            baterias.TryGetValue(ev.BateriaId, out var bat);
            resultado.Add(AResumenReclutador(ev, postulacion, cand, bat, instrumentos));
        }

        return resultado;
    }

    public async Task<IReadOnlyList<EvaluacionCandidatoResumenDto>> ListarMisEvaluacionesAsync(Guid usuarioId, CancellationToken ct = default)
    {
        var candidato = await repo.ObtenerCandidatoPorUsuarioIdAsync(usuarioId, ct);
        if (candidato is null) return [];

        var postulaciones = await repo.ListarPostulacionesDeCandidatoAsync(candidato.Id, ct);
        if (postulaciones.Count == 0) return [];

        var evaluaciones = await repo.ListarEvaluacionesPorPostulacionesAsync(
            postulaciones.Select(p => p.Id).ToList(), ct);

        var baterias = (await repo.ListarBateriasAsync(ct)).ToDictionary(b => b.Id);
        var instrumentos = (await repo.ListarInstrumentosAsync(ct)).ToDictionary(i => i.Id);

        return evaluaciones
            .OrderByDescending(e => e.FechaAsignacion)
            .Select(ev => AResumenCandidato(ev, baterias.GetValueOrDefault(ev.BateriaId), instrumentos))
            .ToList();
    }

    /// <summary>
    /// Permite al candidato autodesbloquear un cuestionario o batería ingresando el código compartido por el reclutador.
    /// Si ya tenía una evaluación en curso o pendiente para esa batería, la reutiliza sin duplicar.
    /// Con el código de una batería, la evaluación queda en el puesto de esa batería (y la ve su empresa). Con el código de
    /// un cuestionario suelto, queda en el puesto general y solo la ve el Administrador.
    /// </summary>
    public async Task<ResultadoOperacion<EvaluacionCandidatoResumenDto>> DesbloquearPorCodigoAsync(
        Guid usuarioId,
        string codigo,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            return ResultadoOperacion<EvaluacionCandidatoResumenDto>.Fallo("Ingresá un código válido para desbloquear la evaluación.");

        var candidato = await repo.ObtenerCandidatoPorUsuarioIdAsync(usuarioId, ct);
        if (candidato is null)
            return ResultadoOperacion<EvaluacionCandidatoResumenDto>.Fallo("No se encontró el perfil de candidato para tu usuario.");

        var codigoNorm = codigo.Trim().ToUpperInvariant();
        var baterias = await repo.ListarBateriasAsync(ct);
        var instrumentos = await repo.ListarInstrumentosAsync(ct);

        Bateria? bateria = baterias.FirstOrDefault(b =>
            b.Activa &&
            string.Equals(CodigosAccesoPsicometria.ParaBateria(b.Id), codigoNorm, StringComparison.OrdinalIgnoreCase));

        if (bateria is null)
        {
            var instrumento = instrumentos
                .Where(i => i.Activo && string.Equals(i.Codigo, codigoNorm, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(i => i.Version)
                .FirstOrDefault();

            if (instrumento is null)
            {
                return ResultadoOperacion<EvaluacionCandidatoResumenDto>.Fallo(
                    $"No se encontró ningún cuestionario o batería activa con el código '{codigoNorm}'.");
            }

            // Solo baterías del puesto general: el código de un cuestionario no suma al candidato al puesto de una empresa.
            bateria = baterias.FirstOrDefault(b =>
                b.Activa &&
                b.PuestoId == Bateria.PuestoGeneralId &&
                b.Instrumentos.Count == 1 &&
                b.Instrumentos[0].InstrumentoId == instrumento.Id);

            if (bateria is null)
            {
                bateria = Bateria.Crear(instrumento.Nombre);
                bateria.AgregarInstrumento(instrumento, 1);
                await repo.AgregarBateriaAsync(bateria, ct);
            }
        }

        var mapaInst = instrumentos.ToDictionary(i => i.Id);
        var idsInst = bateria.Instrumentos.Select(i => i.InstrumentoId).ToList();
        if (idsInst.Any(id => !mapaInst.TryGetValue(id, out var inst) || !inst.Activo))
        {
            return ResultadoOperacion<EvaluacionCandidatoResumenDto>.Fallo(
                "El cuestionario o batería asociado al código se encuentra inactivo.");
        }

        if (!await PuestoDisponibleAsync(bateria.PuestoId, exigirEmpresaPropia: false, esAdministrador: false, ct))
        {
            return ResultadoOperacion<EvaluacionCandidatoResumenDto>.Fallo(
                "El cuestionario o batería asociado al código se encuentra inactivo.");
        }

        // Si el candidato ya tiene una evaluación pendiente o en curso para esta batería, se la devuelve sin duplicar.
        var postulacionesPrevias = await repo.ListarPostulacionesDeCandidatoAsync(candidato.Id, ct);
        if (postulacionesPrevias.Count > 0)
        {
            var evalsPrevias = await repo.ListarEvaluacionesPorPostulacionesAsync(
                postulacionesPrevias.Select(p => p.Id).ToList(), ct);
            var existente = evalsPrevias.FirstOrDefault(e =>
                e.BateriaId == bateria.Id &&
                (e.Estado == EstadosEvaluacion.Asignada || e.Estado == EstadosEvaluacion.EnCurso));

            if (existente is not null)
            {
                return ResultadoOperacion<EvaluacionCandidatoResumenDto>.Ok(
                    AResumenCandidato(existente, bateria, mapaInst));
            }
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var postulacion = await repo.ObtenerOCrearPostulacionAsync(
            bateria.PuestoId,
            candidato.Id,
            usuarioId,
            ahora,
            ct);

        var snapshotVersiones = bateria.Instrumentos
            .Select(bi => (bi.InstrumentoId, bi.Orden))
            .ToList();

        var nuevaEvaluacion = Evaluacion.Asignar(postulacion.Id, bateria.Id, snapshotVersiones, ahora, autodesbloqueada: true);
        await repo.AgregarEvaluacionAsync(nuevaEvaluacion, ct);
        await repo.GuardarCambiosAsync(ct);

        return ResultadoOperacion<EvaluacionCandidatoResumenDto>.Ok(
            AResumenCandidato(nuevaEvaluacion, bateria, mapaInst));
    }

    /// <summary>
    /// Devuelve la evaluación para rendir solo si pertenece al candidato autenticado; null si no existe o es de otro (404).
    /// </summary>
    public async Task<EvaluacionParaRendirDto?> ObtenerParaRendirAsync(Guid usuarioId, Guid evaluacionId, CancellationToken ct = default)
    {
        var (evaluacion, candidato, _) = await ObtenerEvaluacionPropiaAsync(usuarioId, evaluacionId, ct);
        if (evaluacion is null || candidato is null) return null;

        var bateria = await repo.ObtenerBateriaAsync(evaluacion.BateriaId, ct);
        var idsInst = evaluacion.Instrumentos.OrderBy(i => i.Orden).Select(i => i.InstrumentoId).ToList();
        var instrumentos = (await repo.ObtenerInstrumentosCompletosAsync(idsInst, ct)).ToDictionary(i => i.Id);
        var consentimiento = consentimientoVerificador is not null
            ? await consentimientoVerificador.TieneConsentimientoVigenteAsync(candidato.Id, ct)
            : await repo.TieneConsentimientoVigenteAsync(candidato.Id, ct);

        var itemsParaRendir = new List<ItemParaRendirDto>();
        var ordenGlobal = 1;

        foreach (var evInst in evaluacion.Instrumentos.OrderBy(i => i.Orden))
        {
            if (!instrumentos.TryGetValue(evInst.InstrumentoId, out var inst)) continue;
            foreach (var item in inst.Items.OrderBy(x => x.Orden))
            {
                itemsParaRendir.Add(new ItemParaRendirDto(
                    item.Id,
                    inst.Id,
                    inst.Nombre,
                    ordenGlobal++,
                    item.Orden,
                    item.Enunciado,
                    item.Opciones
                        .OrderBy(o => o.Orden)
                        .Select(o => new OpcionParaRendirDto(o.Id, o.Orden, o.Texto))
                        .ToList()));
            }
        }

        var respondidos = evaluacion.Respuestas
            .Where(r => r.OpcionRespuestaId.HasValue)
            .Select(r => new RespuestaGuardadaDto(r.ItemId, r.OpcionRespuestaId, r.LatenciaMs))
            .ToList();

        var idsRespondidos = respondidos.Select(r => r.ItemId).ToHashSet();
        var siguienteItem = itemsParaRendir.FirstOrDefault(i => !idsRespondidos.Contains(i.Id))?.Id;

        return new EvaluacionParaRendirDto(
            evaluacion.Id,
            bateria?.Nombre ?? itemsParaRendir.FirstOrDefault()?.InstrumentoNombre ?? "Evaluación",
            evaluacion.Estado,
            consentimiento,
            TextoConsentimientoVigente,
            itemsParaRendir,
            respondidos,
            siguienteItem);
    }

    public async Task<ResultadoOperacion<EvaluacionParaRendirDto>?> IniciarAsync(
        Guid usuarioId,
        Guid evaluacionId,
        IniciarEvaluacionRequest req,
        CancellationToken ct = default)
    {
        var (evaluacion, candidato, _) = await ObtenerEvaluacionPropiaAsync(usuarioId, evaluacionId, ct);
        if (evaluacion is null || candidato is null) return null;

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var yaConsintio = consentimientoVerificador is not null
            ? await consentimientoVerificador.TieneConsentimientoVigenteAsync(candidato.Id, ct)
            : await repo.TieneConsentimientoVigenteAsync(candidato.Id, ct);

        if (!yaConsintio)
        {
            if (!req.AceptaTratamientoDatos || !req.AceptaUsoIA)
            {
                return ResultadoOperacion<EvaluacionParaRendirDto>.Fallo(
                    "Debés aceptar el consentimiento informado y el aviso de uso de IA antes de iniciar la evaluación.");
            }

            var consentimiento = ConsentimientoInformado.Registrar(
                candidato.Id,
                req.AceptaTratamientoDatos,
                req.AceptaUsoIA,
                ahora);
            await repo.RegistrarConsentimientoAsync(consentimiento, ct);
        }

        try
        {
            evaluacion.Iniciar(ahora);
            await repo.GuardarCambiosAsync(ct);

            var vista = await ObtenerParaRendirAsync(usuarioId, evaluacionId, ct);
            return ResultadoOperacion<EvaluacionParaRendirDto>.Ok(vista!);
        }
        catch (TransicionEstadoInvalidaException ex)
        {
            return ResultadoOperacion<EvaluacionParaRendirDto>.Fallo(ex.Message);
        }
    }

    public async Task<ResultadoOperacion<RespuestaGuardadaDto>?> GuardarRespuestaAsync(
        Guid usuarioId,
        Guid evaluacionId,
        GuardarRespuestaRequest req,
        CancellationToken ct = default)
    {
        var (evaluacion, _, _) = await ObtenerEvaluacionPropiaAsync(usuarioId, evaluacionId, ct);
        if (evaluacion is null) return null;

        var idsInst = evaluacion.Instrumentos.Select(i => i.InstrumentoId).ToList();
        var instrumentos = await repo.ObtenerInstrumentosCompletosAsync(idsInst, ct);
        var item = instrumentos.SelectMany(i => i.Items).FirstOrDefault(i => i.Id == req.ItemId);

        if (item is null)
            return ResultadoOperacion<RespuestaGuardadaDto>.Fallo("El ítem no pertenece a esta evaluación.");

        if (item.Opciones.All(o => o.Id != req.OpcionRespuestaId))
            return ResultadoOperacion<RespuestaGuardadaDto>.Fallo("La opción seleccionada no pertenece al ítem.");

        try
        {
            var ahora = reloj.GetUtcNow().UtcDateTime;
            var existia = evaluacion.Respuestas.Any(r => r.ItemId == req.ItemId);
            var respuesta = evaluacion.RegistrarRespuesta(req.ItemId, req.OpcionRespuestaId, req.LatenciaMs, ahora);

            await repo.GuardarRespuestaAsync(evaluacion, respuesta, !existia, ct);
            await repo.GuardarCambiosAsync(ct);

            return ResultadoOperacion<RespuestaGuardadaDto>.Ok(
                new RespuestaGuardadaDto(respuesta.ItemId, respuesta.OpcionRespuestaId, respuesta.LatenciaMs));
        }
        catch (Exception ex) when (ex is TransicionEstadoInvalidaException or ArgumentException)
        {
            return ResultadoOperacion<RespuestaGuardadaDto>.Fallo(ex.Message);
        }
    }

    /// <summary>
    /// Envío definitivo idempotente: valida que no falten respuestas, ejecuta el motor determinístico (EVA-02),
    /// después la cadena de detectores de validez (EVA-05), y confirma cierre, puntajes, resultados de validez,
    /// postulación y auditoría en una sola unidad de trabajo. Si algo falla, no se confirma nada y la evaluación
    /// sigue EnCurso, así que el candidato puede reintentar. Una falla de la cadena de validez no impide el envío.
    /// </summary>
    public async Task<ResultadoOperacion<EvaluacionCandidatoResumenDto>?> EnviarYCorregirAsync(
        Guid usuarioId,
        Guid evaluacionId,
        CancellationToken ct = default)
    {
        var (evaluacion, _, postulacion) = await ObtenerEvaluacionPropiaAsync(usuarioId, evaluacionId, ct);
        if (evaluacion is null) return null;

        var bateria = await repo.ObtenerBateriaAsync(evaluacion.BateriaId, ct);
        var idsInst = evaluacion.Instrumentos.OrderBy(i => i.Orden).Select(i => i.InstrumentoId).ToList();
        var instrumentos = await repo.ObtenerInstrumentosCompletosAsync(idsInst, ct);
        var mapaInst = instrumentos.ToDictionary(i => i.Id);

        // Idempotencia (EVA-04 punto 9): si ya está Corregida, devuelve el resumen sin recalcular ni duplicar.
        if (evaluacion.Estado == EstadosEvaluacion.Corregida)
        {
            return ResultadoOperacion<EvaluacionCandidatoResumenDto>.Ok(
                AResumenCandidato(evaluacion, bateria, mapaInst));
        }

        if (evaluacion.Instrumentos.Any(ei => !mapaInst.ContainsKey(ei.InstrumentoId)))
            return ResultadoOperacion<EvaluacionCandidatoResumenDto>.Fallo("Uno de los instrumentos de la evaluación no está disponible.");

        try
        {
            await unidadDeTrabajo.EjecutarAsync(async ctUnidad =>
            {
                var ahora = reloj.GetUtcNow().UtcDateTime;
                var respuestasEntrada = evaluacion.Respuestas
                    .Select(r => new RespuestaEntrada(r.ItemId, r.OpcionRespuestaId))
                    .ToList();

                var todosLosPuntajes = new List<Puntaje>();
                foreach (var evInst in evaluacion.Instrumentos.OrderBy(i => i.Orden))
                {
                    var inst = mapaInst[evInst.InstrumentoId];
                    var respuestasDelInstrumento = inst.Items
                        .Select(item => respuestasEntrada.FirstOrDefault(r => r.ItemId == item.Id))
                        .Where(r => r is not null)
                        .Cast<RespuestaEntrada>()
                        .ToList();

                    var estrategia = correctorFactory.Resolver(inst.TipoCorreccion);
                    var resultado = estrategia.Corregir(evaluacion.Id, inst, respuestasDelInstrumento, ahora);
                    todosLosPuntajes.AddRange(resultado.Puntajes);
                }

                evaluacion.MarcarCompletada(ahora);
                await repo.RegistrarCorreccionAsync(evaluacion, todosLosPuntajes, postulacion, ctUnidad);

                // RF-07: solo marca para revisión profesional; nunca invalida ni cambia la corrección.
                var instrumentosEnOrden = evaluacion.Instrumentos
                    .OrderBy(i => i.Orden)
                    .Select(i => mapaInst[i.InstrumentoId])
                    .ToList();
                await validez.EvaluarYRegistrarAsync(evaluacion, instrumentosEnOrden, ctUnidad);

                // Sin datos personales: solo estado y cantidad de puntajes (C-5).
                await auditoria.RegistrarAsync(
                    AccionEnvioDefinitivo,
                    nameof(Evaluacion),
                    evaluacion.Id,
                    $"Estado={evaluacion.Estado}; Puntajes={todosLosPuntajes.Count}",
                    ctUnidad);
            }, ct);

            return ResultadoOperacion<EvaluacionCandidatoResumenDto>.Ok(
                AResumenCandidato(evaluacion, bateria, mapaInst));
        }
        catch (Exception ex) when (ex is TransicionEstadoInvalidaException or InvalidOperationException or ArgumentException)
        {
            return ResultadoOperacion<EvaluacionCandidatoResumenDto>.Fallo(ex.Message);
        }
    }

    /// <summary>
    /// Resultados de validez de una evaluación (RF-07). Mismo aislamiento que <see cref="ListarParaReclutadorAsync"/>.
    /// Devuelve null si no existe o es ajena (404). Antes del envío definitivo la lista está vacía.
    /// </summary>
    public async Task<ValidezEvaluacionDto?> ObtenerValidezAsync(
        Guid usuarioId,
        bool esAdministrador,
        Guid evaluacionId,
        CancellationToken ct = default)
    {
        var evaluacion = await repo.ObtenerEvaluacionCompletaAsync(evaluacionId, ct);
        if (evaluacion is null) return null;

        var postulacion = await repo.ObtenerPostulacionAsync(evaluacion.PostulacionId, ct);
        if (postulacion is null) return null;

        if (!await PuedeAccederReclutadorAsync(evaluacion, postulacion, usuarioId, esAdministrador, ct))
            return null;

        var resultados = await validez.ListarAsync(evaluacion.Id, ct);
        return new ValidezEvaluacionDto(
            evaluacion.Id,
            evaluacion.Estado,
            resultados.Any(r => r.Marcado),
            AvisoValidez,
            resultados
                .Select(r => new ResultadoValidezDto(r.Detector, r.Valor, r.Umbral, r.Marcado, r.Detalle))
                .ToList());
    }

    /// <summary>
    /// Contraste perfil vs. requerido (RF-06, C-6 REST). Null si no existe o es ajena (404); Conflicto si aún no está corregida.
    /// </summary>
    public async Task<(PerfilEvaluacionDto? Perfil, bool NoCorregida)> ObtenerPerfilAsync(
        Guid usuarioId, bool esAdministrador, Guid evaluacionId, CancellationToken ct = default)
    {
        var evaluacion = await repo.ObtenerEvaluacionCompletaAsync(evaluacionId, ct);
        if (evaluacion is null || servicioPerfil is null) return (null, false);
        var postulacion = await repo.ObtenerPostulacionAsync(evaluacion.PostulacionId, ct);
        if (postulacion is null) return (null, false);
        if (!await PuedeAccederReclutadorAsync(evaluacion, postulacion, usuarioId, esAdministrador, ct)) return (null, false);
        if (evaluacion.Estado != EstadosEvaluacion.Corregida) return (null, true);
        return (await servicioPerfil.CalcularAsync(evaluacionId, ct), false);
    }

    // ---------- Contrato C-10: IEstadoEvaluacionLectura ----------

    public async Task<IReadOnlyList<EstadoEvaluacionPostulacionDto>> ObtenerPorPostulacionAsync(Guid postulacionId, CancellationToken ct = default)
    {
        var evaluaciones = await repo.ListarEvaluacionesPorPostulacionesAsync([postulacionId], ct);
        var conMarcas = await validez.EvaluacionesConMarcasAsync(evaluaciones.Select(e => e.Id).ToList(), ct);
        return evaluaciones
            .Select(e => new EstadoEvaluacionPostulacionDto(
                e.Id,
                e.PostulacionId,
                e.Estado,
                e.FechaAsignacion,
                e.FechaInicio,
                e.FechaEnvio,
                e.FechaCorreccion,
                TieneMarcasValidez: conMarcas.Contains(e.Id)))
            .ToList();
    }

    public async Task<Guid?> ObtenerPostulacionDeEvaluacionAsync(Guid evaluacionId, CancellationToken ct = default)
    {
        var ev = await repo.ObtenerEvaluacionCompletaAsync(evaluacionId, ct);
        return ev?.PostulacionId;
    }

    public async Task<bool> EsAutodesbloqueadaAsync(Guid evaluacionId, CancellationToken ct = default)
    {
        var ev = await repo.ObtenerEvaluacionCompletaAsync(evaluacionId, ct);
        return ev?.Autodesbloqueada ?? false;
    }

    // ---------- Auxiliares privados ----------

    /// <summary>
    /// Aislamiento por empresa (EVA-04, RNF-01). Una evaluación autodesbloqueada pertenece a la empresa dueña del puesto
    /// de la batería, no a quien creó la postulación; sin puesto real (puesto general) solo la ve el Administrador.
    /// El resto sigue a su postulación.
    /// </summary>
    private async Task<bool> PuedeAccederReclutadorAsync(
        Evaluacion evaluacion,
        Postulacion postulacion,
        Guid usuarioId,
        bool esAdministrador,
        CancellationToken ct)
    {
        if (esAdministrador) return true;
        if (evaluacion.Autodesbloqueada) return await EsPuestoDeMiEmpresaAsync(postulacion.PuestoId, ct);
        return await PuedeVerPostulacionAsync(postulacion, usuarioId, esAdministrador: false, ct);
    }

    /// <summary>Postulación propia (por UsuarioId o ReclutadorId) o de la empresa del usuario, leída por C-2.</summary>
    private async Task<bool> PuedeVerPostulacionAsync(
        Postulacion postulacion,
        Guid usuarioId,
        bool esAdministrador,
        CancellationToken ct)
    {
        if (esAdministrador) return true;
        if (postulacion.ReclutadorId == usuarioId) return true;
        if (currentUser?.ReclutadorId is { } recId && recId != Guid.Empty && postulacion.ReclutadorId == recId)
            return true;

        if (EmpresaDelUsuario is not { } empresa || postulacionLectura is null) return false;
        var lectura = await postulacionLectura.ObtenerAsync(postulacion.Id, ct);
        return lectura?.EmpresaId == empresa;
    }

    private async Task<bool> EsPuestoDeMiEmpresaAsync(Guid puestoId, CancellationToken ct)
    {
        if (EmpresaDelUsuario is not { } empresa || postulacionLectura is null) return false;
        var puesto = await postulacionLectura.ObtenerPuestoAsync(puestoId, ct);
        return puesto is not null && puesto.EmpresaId == empresa;
    }

    /// <summary>
    /// El puesto general no está en Gestión y siempre está disponible. Un puesto real tiene que existir, estar activo y,
    /// si se pide, ser de la empresa del usuario (el Administrador no tiene empresa). Sin C-2 no se puede verificar: falla cerrada.
    /// </summary>
    private async Task<bool> PuestoDisponibleAsync(Guid puestoId, bool exigirEmpresaPropia, bool esAdministrador, CancellationToken ct)
    {
        if (puestoId == Bateria.PuestoGeneralId) return true;
        if (postulacionLectura is null) return false;

        var puesto = await postulacionLectura.ObtenerPuestoAsync(puestoId, ct);
        if (puesto is null || !puesto.Activo) return false;
        if (!exigirEmpresaPropia || esAdministrador) return true;
        return EmpresaDelUsuario is { } empresa && puesto.EmpresaId == empresa;
    }

    private Guid? EmpresaDelUsuario => currentUser?.EmpresaId is { } e && e != Guid.Empty ? e : null;

    private async Task<(Evaluacion? Evaluacion, Candidato? Candidato, Postulacion? Postulacion)> ObtenerEvaluacionPropiaAsync(
        Guid usuarioId,
        Guid evaluacionId,
        CancellationToken ct)
    {
        var candidato = await repo.ObtenerCandidatoPorUsuarioIdAsync(usuarioId, ct);
        if (candidato is null) return (null, null, null);

        var evaluacion = await repo.ObtenerEvaluacionCompletaAsync(evaluacionId, ct);
        if (evaluacion is null) return (null, candidato, null);

        var postulacion = await repo.ObtenerPostulacionAsync(evaluacion.PostulacionId, ct);
        if (postulacion is null || postulacion.CandidatoId != candidato.Id)
            return (null, candidato, null);

        return (evaluacion, candidato, postulacion);
    }

    private static EvaluacionCandidatoResumenDto AResumenCandidato(
        Evaluacion ev,
        Bateria? bateria,
        IReadOnlyDictionary<Guid, Instrumento> instrumentos)
    {
        var nombresInst = new List<string>();
        var totalItems = 0;

        foreach (var ei in ev.Instrumentos.OrderBy(i => i.Orden))
        {
            if (instrumentos.TryGetValue(ei.InstrumentoId, out var inst))
            {
                nombresInst.Add(inst.Nombre);
                totalItems += inst.Items.Count;
            }
        }

        var respondidos = ev.Respuestas.Count(r => r.OpcionRespuestaId.HasValue);
        var titulo = bateria?.Nombre ?? (nombresInst.Count > 0 ? string.Join(" + ", nombresInst) : "Evaluación psicológica");

        return new EvaluacionCandidatoResumenDto(
            ev.Id,
            titulo,
            nombresInst,
            ev.Estado,
            totalItems,
            respondidos,
            ev.FechaAsignacion,
            ev.FechaInicio,
            ev.FechaEnvio);
    }

    private static EvaluacionResumenReclutadorDto AResumenReclutador(
        Evaluacion ev,
        Postulacion postulacion,
        CandidatoAsignableDto? candidato,
        Bateria? bateria,
        IReadOnlyDictionary<Guid, Instrumento> instrumentos)
    {
        var totalItems = 0;
        var nombresInst = new List<string>();

        foreach (var ei in ev.Instrumentos.OrderBy(i => i.Orden))
        {
            if (instrumentos.TryGetValue(ei.InstrumentoId, out var inst))
            {
                totalItems += inst.Items.Count;
                nombresInst.Add($"{inst.Nombre} (v{inst.Version})");
            }
        }

        var respondidos = ev.Respuestas.Count(r => r.OpcionRespuestaId.HasValue);

        var puntajesDim = new List<PuntajeDimensionResumenDto>();
        foreach (var p in ev.Puntajes.Where(p => p.Nivel == NivelesPuntaje.Dimension && p.DimensionId.HasValue))
        {
            instrumentos.TryGetValue(p.InstrumentoId, out var inst);
            var dim = inst?.Dimensiones.FirstOrDefault(d => d.Id == p.DimensionId!.Value);
            var descriptor = dim?.Baremos
                .FirstOrDefault(b => p.ValorBruto >= b.PuntajeDesde && p.ValorBruto <= b.PuntajeHasta)
                ?.Descriptor;

            puntajesDim.Add(new PuntajeDimensionResumenDto(
                p.InstrumentoId,
                inst?.Nombre ?? "",
                dim?.Codigo ?? "",
                dim?.Nombre ?? "",
                p.ValorBruto,
                p.Percentil,
                descriptor));
        }

        var totales = ev.Puntajes.Where(p => p.Nivel == NivelesPuntaje.Total).ToList();
        decimal? puntajeTotal = totales.Count > 0 ? totales.Sum(t => t.ValorBruto) : null;

        var nombreCandidato = candidato is not null
            ? $"{candidato.Nombre} {candidato.Apellido}".Trim()
            : "Candidato";

        return new EvaluacionResumenReclutadorDto(
            ev.Id,
            postulacion.Id,
            postulacion.CandidatoId,
            nombreCandidato,
            candidato?.Email ?? "",
            ev.BateriaId,
            bateria?.Nombre ?? string.Join(" + ", nombresInst),
            ev.Estado,
            totalItems,
            respondidos,
            ev.FechaAsignacion,
            ev.FechaInicio,
            ev.FechaEnvio,
            ev.FechaCorreccion,
            puntajeTotal,
            puntajesDim.OrderBy(d => d.DimensionCodigo).ToList());
    }
}
