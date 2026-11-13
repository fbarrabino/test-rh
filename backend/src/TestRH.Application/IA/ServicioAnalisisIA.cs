using System.Text.Json;
using TestRH.Application.Auth;
using TestRH.Application.Psicometria;
using TestRH.Domain;

namespace TestRH.Application.IA;

/// <summary>Facade del módulo de IA: única puerta de entrada para los controladores (RF-09, RF-10, ADR 0007).</summary>
public interface IAnalisisIA
{
    Task<ResultadoInformeIA> GenerarInformeAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default);
    Task<ResultadoInformeIA> ObtenerInformeAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default);
}

/// <summary>
/// Orquesta autorización (C-10 y C-2), perfil (C-6), envío por el decorador de anonimización, lectura de la
/// respuesta, guardarraíl, persistencia y registro de cada solicitud. Ante un fallo del proveedor no lanza: devuelve NoDisponible (RNF-04).
/// Si la respuesta trae lenguaje prohibido se regenera hasta <paramref name="maxRegeneraciones"/> veces con la instrucción
/// reforzada; si persiste, el texto no se guarda (ADR 0007, punto 5).
/// </summary>
public sealed class ServicioAnalisisIA(
    IEstadoEvaluacionLectura evaluaciones,
    IPostulacionLectura postulaciones,
    IPerfilCalculadoLectura perfiles,
    IClienteIA cliente,
    IInformeIARepositorio informes,
    IRegistroSolicitudesIA registro,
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

    /// <summary>Se agrega al prompt cuando una respuesta no pasó el guardarraíl.</summary>
    public const string RefuerzoGuardarrail =
        "\nLa respuesta anterior se descartó porque contenía un veredicto, una recomendación de contratación o " +
        "terminología clínica. Redactá todo de nuevo sin ninguna de esas expresiones, ni siquiera para negarlas.";

    private const string SinRespuesta = "sin-respuesta";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<ResultadoInformeIA> GenerarInformeAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default)
    {
        if (!await PuedeAccederAsync(evaluacionId, usuarioId, rol, ct)) return new(ResultadoPedidoIA.NoEncontrada);

        var perfil = await perfiles.ObtenerAsync(evaluacionId, ct);
        if (perfil is null) return new(ResultadoPedidoIA.NoEncontrada);
        if (!perfil.Corregida) return new(ResultadoPedidoIA.NoCorregida);

        var inicioTotal = reloj.GetTimestamp();
        var instrucciones = InstruccionesInforme;
        for (var regeneraciones = 0; ; regeneraciones++)
        {
            var solicitud = new SolicitudAnonimaIA(TipoSalidaIA.InformePerfil, instrucciones, perfil.Dimensiones, perfil.MarcasValidez);
            var inicio = reloj.GetTimestamp();
            var intentoId = Guid.NewGuid();
            RespuestaClienteIA respuesta;
            try
            {
                respuesta = await cliente.GenerarAsync(solicitud, ct);
            }
            catch (EnvioIABloqueadoException e)
            {
                return await NoDisponibleAsync(e.IntentoId, evaluacionId, ResultadosSolicitudIA.BloqueadaAnonimizacion, SinRespuesta, inicio, ct);
            }
            catch (FalloProveedorIAException e)
            {
                return await NoDisponibleAsync(intentoId, evaluacionId, e.Resultado, SinRespuesta, inicio, ct);
            }

            var leida = Leer(respuesta.Texto);
            if (leida is null)
                return await NoDisponibleAsync(intentoId, evaluacionId, ResultadosSolicitudIA.Error, respuesta.ModeloVersion, inicio, ct);

            var (contenido, guia) = leida.Value;
            if (GuardarrailContenidoIA.Buscar(TipoSalidaIA.InformePerfil, Textos(contenido, guia)) is not null)
            {
                if (regeneraciones >= maxRegeneraciones)
                    return await NoDisponibleAsync(intentoId, evaluacionId, ResultadosSolicitudIA.RechazadaGuardarrail, respuesta.ModeloVersion, inicio, ct);
                await RegistrarAsync(intentoId, evaluacionId, ResultadosSolicitudIA.RechazadaGuardarrail, respuesta.ModeloVersion, inicio, ct);
                instrucciones = InstruccionesInforme + RefuerzoGuardarrail;
                continue;
            }

            var informe = new InformeIAGuardado(evaluacionId, contenido, guia, respuesta.ModeloVersion, DuracionMs(inicioTotal), Ahora());
            await informes.GuardarAsync(informe, ct);
            await RegistrarAsync(intentoId, evaluacionId, ResultadosSolicitudIA.Exitosa, respuesta.ModeloVersion, inicio, ct);
            return new(ResultadoPedidoIA.Ok, ADto(informe));
        }
    }

    public async Task<ResultadoInformeIA> ObtenerInformeAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default)
    {
        if (!await PuedeAccederAsync(evaluacionId, usuarioId, rol, ct)) return new(ResultadoPedidoIA.NoEncontrada);
        if (await perfiles.ObtenerAsync(evaluacionId, ct) is null) return new(ResultadoPedidoIA.NoEncontrada);

        // ponytail: NoDisponible en la consulta necesita el registro de solicitudes de IA-05; hasta entonces, Pendiente.
        var informe = await informes.ObtenerAsync(evaluacionId, ct);
        return new(ResultadoPedidoIA.Ok, informe is null ? SinContenido(evaluacionId, EstadosInformeIA.Pendiente) : ADto(informe));
    }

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

        if (rol == Roles.Reclutador)
        {
            if (postulacion.ReclutadorId == usuarioId) return true;
            if (currentUser?.ReclutadorId is { } recId && recId != Guid.Empty && postulacion.ReclutadorId == recId)
                return true;
            if ((postulacion.EmpresaId is null || postulacion.EmpresaId == Guid.Empty)
                && await evaluaciones.EsAutodesbloqueadaAsync(evaluacionId, ct))
                return true;
        }

        return currentUser?.EmpresaId is { } empUsuario
            && empUsuario != Guid.Empty
            && postulacion.EmpresaId == empUsuario;
    }

    private async Task<ResultadoInformeIA> NoDisponibleAsync(
        Guid intentoId, Guid evaluacionId, string resultado, string modeloVersion, long inicio, CancellationToken ct)
    {
        await RegistrarAsync(intentoId, evaluacionId, resultado, modeloVersion, inicio, ct);
        return new(ResultadoPedidoIA.NoDisponible, SinContenido(evaluacionId, EstadosInformeIA.NoDisponible));
    }

    private Task RegistrarAsync(Guid intentoId, Guid evaluacionId, string resultado, string modeloVersion, long inicio, CancellationToken ct) =>
        registro.RegistrarAsync(new(intentoId, evaluacionId, Ahora(), resultado, modeloVersion, DuracionMs(inicio)), ct);

    /// <summary>Todo el texto que redactó la IA: es lo que revisa el guardarraíl (los códigos de dimensión no).</summary>
    private static IEnumerable<string> Textos(ContenidoInformeIA c, IReadOnlyList<string> guia) =>
        [c.Resumen, .. c.Dimensiones.SelectMany(d => new[] { d.Nombre, d.Descripcion }), .. c.Coincidencias, .. c.Brechas,
            .. c.AspectosAProfundizar, .. guia];

    private static (ContenidoInformeIA Contenido, IReadOnlyList<string> Guia)? Leer(string texto)
    {
        RespuestaInforme? r;
        try
        {
            r = JsonSerializer.Deserialize<RespuestaInforme>(texto, Json);
        }
        catch (JsonException)
        {
            return null;
        }
        if (r is null || string.IsNullOrWhiteSpace(r.Resumen)) return null;

        var contenido = new ContenidoInformeIA(
            r.Resumen, r.Dimensiones ?? [], r.Coincidencias ?? [], r.Brechas ?? [], r.AspectosAProfundizar ?? []);
        return (contenido, r.GuiaEntrevista ?? []);
    }

    private static InformeIADto ADto(InformeIAGuardado i) =>
        new(i.EvaluacionId, EstadosInformeIA.Generado, i.Contenido, i.GuiaEntrevista, i.FechaGeneracion, i.ModeloVersion);

    private static InformeIADto SinContenido(Guid evaluacionId, string estado) => new(evaluacionId, estado, null, null, null, null);

    private DateTime Ahora() => reloj.GetUtcNow().UtcDateTime;

    private int DuracionMs(long inicio) => (int)reloj.GetElapsedTime(inicio).TotalMilliseconds;

    /// <summary>Forma del JSON que devuelve el proveedor (salida estructurada).</summary>
    private sealed record RespuestaInforme(
        string? Resumen,
        List<DimensionInformeIA>? Dimensiones,
        List<string>? Coincidencias,
        List<string>? Brechas,
        List<string>? AspectosAProfundizar,
        List<string>? GuiaEntrevista);
}
