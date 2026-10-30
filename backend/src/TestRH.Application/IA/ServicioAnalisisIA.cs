using System.Text.Json;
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
/// respuesta, persistencia y registro de la solicitud. Ante un fallo del proveedor no lanza: devuelve NoDisponible (RNF-04).
/// </summary>
public sealed class ServicioAnalisisIA(
    IEstadoEvaluacionLectura evaluaciones,
    IPostulacionLectura postulaciones,
    IPerfilCalculadoLectura perfiles,
    IClienteIA cliente,
    IInformeIARepositorio informes,
    IRegistroSolicitudesIA registro,
    TimeProvider reloj) : IAnalisisIA
{
    /// <summary>Instrucciones provisorias; el prompt definitivo y el guardarraíl llegan en IA-03.</summary>
    public const string InstruccionesInforme =
        "Sos un asistente que redacta informes de perfil laboral para un reclutador a partir de puntajes psicométricos ya calculados. " +
        "No emitas veredictos de aptitud, no recomiendes contratar ni descartar y no hagas diagnósticos clínicos: " +
        "el sistema evidencia y explica, decide el reclutador. " +
        "Respondé solo con un objeto JSON con las claves resumen, dimensiones (codigo, nombre, descripcion), " +
        "coincidencias, brechas, aspectosAProfundizar y guiaEntrevista, usando los datos que siguen.";

    private const string SinRespuesta = "sin-respuesta";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<ResultadoInformeIA> GenerarInformeAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct = default)
    {
        if (!await PuedeAccederAsync(evaluacionId, usuarioId, rol, ct)) return new(ResultadoPedidoIA.NoEncontrada);

        var perfil = await perfiles.ObtenerAsync(evaluacionId, ct);
        if (perfil is null) return new(ResultadoPedidoIA.NoEncontrada);
        if (!perfil.Corregida) return new(ResultadoPedidoIA.NoCorregida);

        var solicitud = new SolicitudAnonimaIA(TipoSalidaIA.InformePerfil, InstruccionesInforme, perfil.Dimensiones, perfil.MarcasValidez);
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

        var informe = new InformeIAGuardado(
            evaluacionId, leida.Value.Contenido, leida.Value.Guia, respuesta.ModeloVersion, DuracionMs(inicio), Ahora());
        await informes.GuardarAsync(informe, ct);
        await registro.RegistrarAsync(
            new(intentoId, evaluacionId, Ahora(), ResultadosSolicitudIA.Exitosa, respuesta.ModeloVersion, informe.DuracionMs), ct);
        return new(ResultadoPedidoIA.Ok, ADto(informe));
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
    /// Administrador: todas. Reclutador: solo las de sus postulaciones (C-10 → C-2).
    /// Empresa: necesita EmpresaId de C-1 y C-2 (GES-01, GES-03); mientras tanto no accede. El resto, nunca.
    /// </summary>
    private async Task<bool> PuedeAccederAsync(Guid evaluacionId, Guid usuarioId, string rol, CancellationToken ct)
    {
        if (rol == Roles.Administrador) return true;
        if (rol != Roles.Reclutador) return false;

        var postulacionId = await evaluaciones.ObtenerPostulacionDeEvaluacionAsync(evaluacionId, ct);
        if (postulacionId is null) return false;
        var postulacion = await postulaciones.ObtenerAsync(postulacionId.Value, ct);
        return postulacion?.ReclutadorId == usuarioId;
    }

    private async Task<ResultadoInformeIA> NoDisponibleAsync(
        Guid intentoId, Guid evaluacionId, string resultado, string modeloVersion, long inicio, CancellationToken ct)
    {
        await registro.RegistrarAsync(new(intentoId, evaluacionId, Ahora(), resultado, modeloVersion, DuracionMs(inicio)), ct);
        return new(ResultadoPedidoIA.NoDisponible, SinContenido(evaluacionId, EstadosInformeIA.NoDisponible));
    }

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
