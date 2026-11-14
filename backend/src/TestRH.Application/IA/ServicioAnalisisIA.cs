using System.Text;
using System.Text.Json;
using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.Psicometria;
using TestRH.Domain;

namespace TestRH.Application.IA;

/// <summary>Facade del módulo de IA: única puerta de entrada para los controladores (RF-09, RF-10, RF-11, ADR 0007).</summary>
public interface IAnalisisIA
{
    Task<ResultadoInformeIA> GenerarInformeAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default);
    Task<ResultadoInformeIA> ObtenerInformeAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default);

    /// <summary>Solo Administrador, que revisa por la profesional (D-07).</summary>
    Task<ResultadoReporteIA> GenerarReporteAsync(Guid evaluacionId, string rol, CancellationToken ct = default);
    Task<ResultadoReporteIA> ObtenerReporteAsync(Guid evaluacionId, string rol, CancellationToken ct = default);
    Task<ResultadoPedidoIA> MarcarReporteRevisadoAsync(Guid evaluacionId, string rol, CancellationToken ct = default);

    /// <summary>
    /// Solo el candidato dueño de la evaluación y solo si el reporte más reciente fue revisado; si no, null (404).
    /// Cada entrega queda en auditoría (C-5).
    /// </summary>
    Task<ReporteCandidatoDto?> ObtenerReporteCandidatoAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default);

    /// <summary>Mismas reglas que <see cref="ObtenerReporteCandidatoAsync"/>, como archivo de texto para descargar.</summary>
    Task<ArchivoReporteDto?> DescargarReporteCandidatoAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default);
}

/// <summary>
/// Orquesta autorización (C-1, C-10 y C-2), perfil (C-6), envío por el decorador de anonimización, lectura de la
/// respuesta, guardarraíl, persistencia y registro de cada solicitud. Ante un fallo del proveedor no lanza: devuelve NoDisponible (RNF-04).
/// Si la respuesta trae lenguaje prohibido (<see cref="GuardarrailContenidoIA"/>, base fija más lo configurado) se regenera
/// hasta <paramref name="maxRegeneraciones"/> veces con la instrucción reforzada; si persiste, el texto no se guarda (ADR 0007, punto 5).
/// </summary>
public sealed class ServicioAnalisisIA(
    IEstadoEvaluacionLectura evaluaciones,
    IPostulacionLectura postulaciones,
    ICandidatoDelUsuarioLectura candidatos,
    IPerfilCalculadoLectura perfiles,
    IClienteIA cliente,
    IInformeIARepositorio informes,
    IReporteDevolutivoRepositorio reportes,
    IRegistroSolicitudesIA registro,
    IAuditoriaRegistro auditoria,
    GuardarrailContenidoIA guardarrail,
    TimeProvider reloj,
    int maxRegeneraciones = 1,
    ICurrentUser? currentUser = null) : IAnalisisIA
{
    /// <summary>
    /// Prompt del informe de perfil (RF-09). Texto fijo: pasa por el escáner del decorador como cualquier otro campo,
    /// así que no puede llevar dos palabras capitalizadas seguidas ni secuencias largas de dígitos.
    /// </summary>
    public const string InstruccionesInforme =
        "Sos un asistente que redacta, para un reclutador, un informe de perfil laboral a partir de puntajes psicométricos " +
        "ya calculados por un motor de corrección. El sistema evidencia y explica; la decisión es siempre del reclutador.\n" +
        "Datos de entrada (JSON): dimensiones, cada una con codigo, nombre, valorBruto, percentil, descriptor, " +
        "requeridoMinimo, requeridoMaximo y estado (Coincide, Brecha o AProfundizar, ya calculado contra el perfil requerido; " +
        "puede faltar); y marcasValidez, cada una con detector y superado (true: el detector superó su umbral).\n" +
        "Reglas:\n" +
        "1. Usá solo los datos recibidos. No inventes puntajes, dimensiones ni antecedentes, y no intentes inferir identidad, " +
        "edad, género, origen ni ningún otro dato de la persona.\n" +
        "2. No emitas veredictos de aptitud ni de idoneidad, no recomiendes contratar, seleccionar ni descartar, " +
        "no compares con otras personas y no uses terminología clínica.\n" +
        "3. Describí tendencias de comportamiento laboral con lenguaje prudente (tiende a, suele, podría), en castellano " +
        "profesional y claro, sin jerga técnica.\n" +
        "4. Respetá el estado recibido: no lo recalcules ni lo contradigas. Sin estado, no hables de coincidencias ni de brechas.\n" +
        "Respondé solo con un objeto JSON con estas claves:\n" +
        "- resumen: dos a cuatro oraciones sobre el perfil en conjunto, sin conclusiones sobre la persona.\n" +
        "- dimensiones: un elemento por dimensión recibida, en el mismo orden, con codigo y nombre tal como llegaron " +
        "y una descripcion de una o dos oraciones que interprete el percentil y el descriptor.\n" +
        "- coincidencias: una frase por cada dimensión con estado Coincide.\n" +
        "- brechas: una frase por cada dimensión con estado Brecha, que diga si queda por debajo o por encima del rango requerido.\n" +
        "- aspectosAProfundizar: una frase por cada dimensión con estado AProfundizar y, si alguna marca de validez " +
        "tiene superado en true, una frase que pida leer esos resultados con cautela.\n" +
        "- guiaEntrevista: de tres a seis preguntas abiertas sobre situaciones laborales concretas, que exploren primero " +
        "las brechas y los aspectos a profundizar. Nada sobre salud, familia, religión, política, origen, edad, género " +
        "ni otros temas ajenos al trabajo.\n" +
        "Si una lista no tiene elementos, devolvela vacía.";

    /// <summary>
    /// Prompt del reporte devolutivo (RF-11): autoconocimiento para el candidato. Recibe la variante de C-6 sin rango
    /// requerido, estado ni marcas de validez, y nombra las palabras que el guardarraíl rechaza en el reporte.
    /// </summary>
    public const string InstruccionesReporte =
        "Sos un asistente que redacta un reporte devolutivo de autoconocimiento laboral para la persona que respondió " +
        "un cuestionario psicométrico, a partir de puntajes ya calculados por un motor de corrección. El reporte es para " +
        "su desarrollo personal y no adelanta ninguna decisión sobre una búsqueda laboral.\n" +
        "Datos de entrada (JSON): dimensiones, cada una con codigo, nombre, valorBruto, percentil y descriptor.\n" +
        "Reglas:\n" +
        "1. Hablale a la persona de vos, con un tono respetuoso, cálido y concreto. Usá solo los datos recibidos y no " +
        "intentes inferir identidad, edad, género, origen ni ningún otro dato personal.\n" +
        "2. No hables de búsquedas laborales, empresas, comparaciones con un perfil esperado, otras personas ni de cómo le fue. " +
        "No uses estas palabras: puesto, vacante, requerido, brecha, coincidencia, selección, seleccionado, descartado, " +
        "candidato, postulación, etapa, apto, idóneo, aprobado ni resultado del proceso.\n" +
        "3. No emitas juicios de aptitud, no compares con otras personas, no uses terminología clínica y no muestres " +
        "números de puntaje: traducí los percentiles a lenguaje cotidiano.\n" +
        "4. Presentá los puntajes más bajos como aspectos para seguir desarrollando, nunca como defectos.\n" +
        "Respondé solo con un objeto JSON con estas claves:\n" +
        "- fortalezas: de dos a cinco frases breves, cada una sobre una tendencia favorable que muestran los datos.\n" +
        "- estiloDeTrabajo: un párrafo de tres a cinco oraciones sobre cómo suele organizarse, colaborar y responder " +
        "a los desafíos, que incluya algún aspecto para seguir desarrollando.\n" +
        "- rolesAfines: de dos a cuatro tipos de tareas o funciones en las que esas tendencias suelen aprovecharse, " +
        "sin nombrar empresas.\n" +
        "Si una lista no tiene elementos, devolvela vacía.";

    /// <summary>
    /// Aviso de uso de IA que acompaña siempre al reporte que recibe el candidato (RF-11, C-7). Texto fijo: no lo redacta la IA.
    /// </summary>
    public const string AvisoUsoIA =
        "Este reporte fue redactado con asistencia de inteligencia artificial a partir de tus respuestas y revisado por " +
        "una profesional antes de llegar a vos. Es una herramienta de autoconocimiento y desarrollo profesional: " +
        "no expresa ninguna evaluación de aptitud ni ninguna decisión sobre una búsqueda laboral.";

    /// <summary>Se agrega al prompt cuando una respuesta no pasó el guardarraíl.</summary>
    public const string RefuerzoGuardarrail =
        "\nLa respuesta anterior se descartó porque usaba expresiones que estas instrucciones prohíben. Redactá todo " +
        "de nuevo respetando cada regla, sin esas expresiones, ni siquiera para negarlas.";

    private const string SinRespuesta = "sin-respuesta";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // ---------- Informe de perfil (RF-09) ----------

    public async Task<ResultadoInformeIA> GenerarInformeAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default)
    {
        if (!await PuedeAccederAsync(evaluacionId, usuarioId, rol, ct)) return new(ResultadoPedidoIA.NoEncontrada);

        var perfil = await perfiles.ObtenerAsync(evaluacionId, ct);
        if (perfil is null) return new(ResultadoPedidoIA.NoEncontrada);
        if (!perfil.Corregida) return new(ResultadoPedidoIA.NoCorregida);

        var generado = await GenerarConGuardarrailAsync(
            evaluacionId, TipoSalidaIA.InformePerfil, InstruccionesInforme,
            i => new SolicitudAnonimaIA(TipoSalidaIA.InformePerfil, i, perfil.Dimensiones, perfil.MarcasValidez),
            LeerInforme, TextosInforme, ct);
        if (generado is null)
            return new(ResultadoPedidoIA.NoDisponible, InformeSinContenido(evaluacionId, EstadosInformeIA.NoDisponible));

        var informe = new InformeIAGuardado(
            evaluacionId, generado.Valor.Contenido, generado.Valor.Guia, generado.ModeloVersion, generado.DuracionMs, Ahora());
        await informes.GuardarAsync(informe, ct);
        return new(ResultadoPedidoIA.Ok, ADto(informe));
    }

    public async Task<ResultadoInformeIA> ObtenerInformeAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default)
    {
        if (!await PuedeAccederAsync(evaluacionId, usuarioId, rol, ct)) return new(ResultadoPedidoIA.NoEncontrada);
        if (await perfiles.ObtenerAsync(evaluacionId, ct) is null) return new(ResultadoPedidoIA.NoEncontrada);

        // Un informe guardado gana aunque un intento posterior haya fallado (C-7, Estados).
        if (await informes.ObtenerAsync(evaluacionId, ct) is { } informe) return new(ResultadoPedidoIA.Ok, ADto(informe));
        return new(ResultadoPedidoIA.Ok, InformeSinContenido(evaluacionId, await EstadoSinContenidoAsync(evaluacionId, TipoSalidaIA.InformePerfil, ct)));
    }

    // ---------- Reporte devolutivo (RF-11) ----------

    public async Task<ResultadoReporteIA> GenerarReporteAsync(Guid evaluacionId, string rol, CancellationToken ct = default)
    {
        if (rol != Roles.Administrador) return new(ResultadoPedidoIA.NoEncontrada);

        var perfil = await perfiles.ObtenerAsync(evaluacionId, ct);
        if (perfil is null) return new(ResultadoPedidoIA.NoEncontrada);
        if (!perfil.Corregida) return new(ResultadoPedidoIA.NoCorregida);

        // Variante de C-6 sin rango requerido, estado ni marcas: lo del puesto no se puede filtrar porque nunca entra.
        var entrada = EntradaReporteIA.DesdePerfil(perfil);
        var generado = await GenerarConGuardarrailAsync(
            evaluacionId, TipoSalidaIA.ReporteDevolutivo, InstruccionesReporte, entrada.ASolicitud, LeerReporte, TextosReporte, ct);
        if (generado is null)
            return new(ResultadoPedidoIA.NoDisponible, ReporteSinContenido(evaluacionId, EstadosInformeIA.NoDisponible));

        // Un reporte nuevo vuelve a necesitar revisión antes de llegar al candidato (D-16).
        var reporte = new ReporteDevolutivoGuardado(Guid.NewGuid(), evaluacionId, generado.Valor, Ahora(), RevisadoPorProfesional: false);
        await reportes.GuardarAsync(reporte, ct);
        return new(ResultadoPedidoIA.Ok, ADto(reporte));
    }

    public async Task<ResultadoReporteIA> ObtenerReporteAsync(Guid evaluacionId, string rol, CancellationToken ct = default)
    {
        if (rol != Roles.Administrador) return new(ResultadoPedidoIA.NoEncontrada);
        if (await perfiles.ObtenerAsync(evaluacionId, ct) is null) return new(ResultadoPedidoIA.NoEncontrada);

        if (await reportes.ObtenerAsync(evaluacionId, ct) is { } reporte) return new(ResultadoPedidoIA.Ok, ADto(reporte));
        return new(ResultadoPedidoIA.Ok, ReporteSinContenido(evaluacionId, await EstadoSinContenidoAsync(evaluacionId, TipoSalidaIA.ReporteDevolutivo, ct)));
    }

    public async Task<ResultadoPedidoIA> MarcarReporteRevisadoAsync(Guid evaluacionId, string rol, CancellationToken ct = default)
    {
        if (rol != Roles.Administrador) return ResultadoPedidoIA.NoEncontrada;
        if (await perfiles.ObtenerAsync(evaluacionId, ct) is null) return ResultadoPedidoIA.NoEncontrada;

        if (await reportes.MarcarRevisadoAsync(evaluacionId, ct) is not { } reporteId) return ResultadoPedidoIA.SinReporte;
        await auditoria.RegistrarAsync("ReporteDevolutivoRevisado", "ReporteDevolutivo", reporteId, "Revisión profesional (D-07, D-16).", ct);
        return ResultadoPedidoIA.Ok;
    }

    public async Task<ReporteCandidatoDto?> ObtenerReporteCandidatoAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default)
    {
        if (await ReporteRevisadoDelCandidatoAsync(evaluacionId, usuarioId, rol, ct) is not { } r) return null;

        await auditoria.RegistrarAsync(
            "ReporteDevolutivoConsultado", "ReporteDevolutivo", r.Id, "Consulta del reporte revisado por el candidato (C-5).", ct);
        return ACandidato(r);
    }

    public async Task<ArchivoReporteDto?> DescargarReporteCandidatoAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default)
    {
        if (await ReporteRevisadoDelCandidatoAsync(evaluacionId, usuarioId, rol, ct) is not { } r) return null;

        await auditoria.RegistrarAsync(
            "ReporteDevolutivoDescargado", "ReporteDevolutivo", r.Id, "Descarga del reporte revisado por el candidato (C-5).", ct);
        return new($"reporte-devolutivo-{r.FechaGeneracion:yyyyMMdd}.txt", ATexto(ACandidato(r)));
    }

    /// <summary>
    /// El reporte más reciente, solo si la evaluación es del candidato autenticado (C-1, C-10 y C-2) y ya fue revisado (D-16).
    /// Sin revisión el candidato no ve nada, ni siquiera que existe o que hubo un fallo: el controlador responde 404.
    /// </summary>
    private async Task<ReporteDevolutivoGuardado?> ReporteRevisadoDelCandidatoAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct)
    {
        if (rol != Roles.Candidato) return null;
        if (await candidatos.ObtenerCandidatoIdAsync(usuarioId, ct) is not { } candidatoId) return null;
        if (await evaluaciones.ObtenerPostulacionDeEvaluacionAsync(evaluacionId, ct) is not { } postulacionId) return null;
        if ((await postulaciones.ObtenerAsync(postulacionId, ct))?.CandidatoId != candidatoId) return null;

        return await reportes.ObtenerAsync(evaluacionId, ct) is { RevisadoPorProfesional: true } r ? r : null;
    }

    // ---------- Común ----------

    /// <summary>
    /// Administrador: todas. Reclutador: propias (UsuarioId o ReclutadorId) o de su empresa. Empresa: de su empresa. El resto, nunca.
    /// </summary>
    private async Task<bool> PuedeAccederAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct)
    {
        if (rol == Roles.Administrador) return true;
        if (rol != Roles.Reclutador && rol != Roles.Empresa) return false;

        var postulacionId = await evaluaciones.ObtenerPostulacionDeEvaluacionAsync(evaluacionId, ct);
        if (postulacionId is null) return false;
        var postulacion = await postulaciones.ObtenerAsync(postulacionId.Value, ct);
        if (postulacion is null) return false;

        // Autodesbloqueo (EVA-04): la evaluación es de la empresa dueña del puesto de la batería, no de quien creó la
        // postulación. Sin puesto real (puesto general) solo accede el Administrador.
        if (await evaluaciones.EsAutodesbloqueadaAsync(evaluacionId, ct))
        {
            var puesto = await postulaciones.ObtenerPuestoAsync(postulacion.PuestoId, ct);
            return puesto is not null
                && currentUser?.EmpresaId is { } empresa
                && empresa != Guid.Empty
                && puesto.EmpresaId == empresa;
        }

        if (rol == Roles.Reclutador)
        {
            if (postulacion.ReclutadorId == usuarioId) return true;
            if (currentUser?.ReclutadorId is { } recId && recId != Guid.Empty && postulacion.ReclutadorId == recId)
                return true;
        }

        return currentUser?.EmpresaId is { } empUsuario
            && empUsuario != Guid.Empty
            && postulacion.EmpresaId == empUsuario;
    }

    /// <summary>
    /// Llama al proveedor por el decorador, lee la respuesta y la pasa por el guardarraíl, regenerando si hace falta.
    /// Registra cada llamada en SolicitudIA. Devuelve null si no hay texto utilizable: el llamador responde NoDisponible.
    /// </summary>
    private async Task<Generacion<T>?> GenerarConGuardarrailAsync<T>(
        Guid evaluacionId, TipoSalidaIA tipo, string instruccionesBase, Func<string, SolicitudAnonimaIA> armarSolicitud,
        Func<string, T?> leer, Func<T, IEnumerable<string>> textos, CancellationToken ct) where T : class
    {
        var inicioTotal = reloj.GetTimestamp();
        var instrucciones = instruccionesBase;
        for (var regeneraciones = 0; ; regeneraciones++)
        {
            var solicitud = armarSolicitud(instrucciones);
            var inicio = reloj.GetTimestamp();
            var intentoId = Guid.NewGuid();
            RespuestaClienteIA respuesta;
            try
            {
                respuesta = await cliente.GenerarAsync(solicitud, ct);
            }
            catch (EnvioIABloqueadoException e)
            {
                await RegistrarAsync(e.IntentoId, evaluacionId, tipo, ResultadosSolicitudIA.BloqueadaAnonimizacion, SinRespuesta, inicio, ct);
                return null;
            }
            catch (FalloProveedorIAException e)
            {
                await RegistrarAsync(intentoId, evaluacionId, tipo, e.Resultado, SinRespuesta, inicio, ct);
                return null;
            }

            if (leer(respuesta.Texto) is not { } valor)
            {
                await RegistrarAsync(intentoId, evaluacionId, tipo, ResultadosSolicitudIA.Error, respuesta.ModeloVersion, inicio, ct);
                return null;
            }

            if (guardarrail.Buscar(tipo, textos(valor)) is null)
            {
                await RegistrarAsync(intentoId, evaluacionId, tipo, ResultadosSolicitudIA.Exitosa, respuesta.ModeloVersion, inicio, ct);
                return new(valor, respuesta.ModeloVersion, DuracionMs(inicioTotal));
            }

            await RegistrarAsync(intentoId, evaluacionId, tipo, ResultadosSolicitudIA.RechazadaGuardarrail, respuesta.ModeloVersion, inicio, ct);
            if (regeneraciones >= maxRegeneraciones) return null;
            instrucciones = instruccionesBase + RefuerzoGuardarrail;
        }
    }

    /// <summary>Sin texto guardado: NoDisponible si el último intento de ese tipo falló, Pendiente si nunca se pidió.</summary>
    private async Task<string> EstadoSinContenidoAsync(Guid evaluacionId, TipoSalidaIA tipo, CancellationToken ct) =>
        await registro.ObtenerUltimoResultadoAsync(evaluacionId, tipo, ct) is null or ResultadosSolicitudIA.Exitosa
            ? EstadosInformeIA.Pendiente
            : EstadosInformeIA.NoDisponible;

    private Task RegistrarAsync(
        Guid intentoId, Guid evaluacionId, TipoSalidaIA tipo, string resultado, string modeloVersion, long inicio, CancellationToken ct) =>
        registro.RegistrarAsync(new(intentoId, evaluacionId, tipo, Ahora(), resultado, modeloVersion, DuracionMs(inicio)), ct);

    /// <summary>Todo el texto que redactó la IA: es lo que revisa el guardarraíl (los códigos de dimensión no).</summary>
    private static IEnumerable<string> TextosInforme(InformeLeido i) =>
        [i.Contenido.Resumen, .. i.Contenido.Dimensiones.SelectMany(d => new[] { d.Nombre, d.Descripcion }), .. i.Contenido.Coincidencias,
            .. i.Contenido.Brechas, .. i.Contenido.AspectosAProfundizar, .. i.Guia];

    private static IEnumerable<string> TextosReporte(ContenidoReporteIA c) => [.. c.Fortalezas, c.EstiloDeTrabajo, .. c.RolesAfines];

    private static InformeLeido? LeerInforme(string texto)
    {
        if (Deserializar<RespuestaInforme>(texto) is not { } r || string.IsNullOrWhiteSpace(r.Resumen)) return null;
        var contenido = new ContenidoInformeIA(
            r.Resumen, r.Dimensiones ?? [], r.Coincidencias ?? [], r.Brechas ?? [], r.AspectosAProfundizar ?? []);
        return new(contenido, r.GuiaEntrevista ?? []);
    }

    private static ContenidoReporteIA? LeerReporte(string texto) =>
        Deserializar<RespuestaReporte>(texto) is { } r && !string.IsNullOrWhiteSpace(r.EstiloDeTrabajo)
            ? new(r.Fortalezas ?? [], r.EstiloDeTrabajo, r.RolesAfines ?? [])
            : null;

    private static T? Deserializar<T>(string texto) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(texto, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static InformeIADto ADto(InformeIAGuardado i) =>
        new(i.EvaluacionId, EstadosInformeIA.Generado, i.Contenido, i.GuiaEntrevista, i.FechaGeneracion, i.ModeloVersion);

    private static ReporteRevisionDto ADto(ReporteDevolutivoGuardado r) =>
        new(r.EvaluacionId, EstadosInformeIA.Generado, r.Contenido, r.RevisadoPorProfesional, r.FechaGeneracion);

    private static ReporteCandidatoDto ACandidato(ReporteDevolutivoGuardado r) =>
        new(r.EvaluacionId, r.Contenido, r.FechaGeneracion, AvisoUsoIA);

    /// <summary>Texto plano del reporte para descargar: solo el contenido revisado, la fecha y el aviso; ningún dato personal.</summary>
    private static string ATexto(ReporteCandidatoDto r)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Reporte devolutivo de autoconocimiento");
        sb.AppendLine($"Fecha de generación: {r.FechaGeneracion:yyyy-MM-dd} (UTC)");
        sb.AppendLine();
        sb.AppendLine("Fortalezas");
        foreach (var f in r.Contenido.Fortalezas) sb.AppendLine($"- {f}");
        sb.AppendLine();
        sb.AppendLine("Estilo de trabajo");
        sb.AppendLine(r.Contenido.EstiloDeTrabajo);
        sb.AppendLine();
        sb.AppendLine("Roles afines");
        foreach (var afin in r.Contenido.RolesAfines) sb.AppendLine($"- {afin}");
        sb.AppendLine();
        sb.AppendLine($"Aviso: {r.AvisoIA}");
        return sb.ToString();
    }

    private static InformeIADto InformeSinContenido(Guid evaluacionId, string estado) => new(evaluacionId, estado, null, null, null, null);

    private static ReporteRevisionDto ReporteSinContenido(Guid evaluacionId, string estado) => new(evaluacionId, estado, null, false, null);

    private DateTime Ahora() => reloj.GetUtcNow().UtcDateTime;

    private int DuracionMs(long inicio) => (int)reloj.GetElapsedTime(inicio).TotalMilliseconds;

    private sealed record Generacion<T>(T Valor, string ModeloVersion, int DuracionMs);

    private sealed record InformeLeido(ContenidoInformeIA Contenido, IReadOnlyList<string> Guia);

    /// <summary>Forma del JSON que devuelve el proveedor para el informe (salida estructurada).</summary>
    private sealed record RespuestaInforme(
        string? Resumen,
        List<DimensionInformeIA>? Dimensiones,
        List<string>? Coincidencias,
        List<string>? Brechas,
        List<string>? AspectosAProfundizar,
        List<string>? GuiaEntrevista);

    /// <summary>Forma del JSON que devuelve el proveedor para el reporte devolutivo.</summary>
    private sealed record RespuestaReporte(List<string>? Fortalezas, string? EstiloDeTrabajo, List<string>? RolesAfines);
}
