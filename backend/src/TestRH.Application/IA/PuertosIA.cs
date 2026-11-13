namespace TestRH.Application.IA;

/// <summary>Contrato C-6 (proveedor: EVA-06). Perfil ya calculado: nunca identidad, puesto ni empresa.</summary>
public interface IPerfilCalculadoLectura
{
    /// <summary>Null si la evaluación no existe.</summary>
    Task<PerfilCalculadoIA?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default);
}

public sealed record PerfilCalculadoIA(
    bool Corregida,
    IReadOnlyList<DimensionAnonimaIA> Dimensiones,
    IReadOnlyList<MarcaValidezIA> MarcasValidez);

/// <summary>
/// Variante de C-6 para el reporte devolutivo (RF-11): solo lo que describe a la persona. Por construcción no tiene
/// rango requerido, estado de contraste, marcas de validez ni ningún dato del puesto o de la empresa.
/// </summary>
public sealed record EntradaReporteIA(IReadOnlyList<DimensionReporteIA> Dimensiones)
{
    /// <summary>Lista blanca: copia de cada dimensión solo código, nombre, valor bruto, percentil y descriptor.</summary>
    public static EntradaReporteIA DesdePerfil(PerfilCalculadoIA perfil) =>
        new(perfil.Dimensiones.Select(d => new DimensionReporteIA(d.Codigo, d.Nombre, d.ValorBruto, d.Percentil, d.Descriptor)).ToList());

    /// <summary>Solicitud para el decorador de anonimización: la misma lista blanca, sin rango, estado ni marcas.</summary>
    public SolicitudAnonimaIA ASolicitud(string instrucciones) => new(
        TipoSalidaIA.ReporteDevolutivo,
        instrucciones,
        Dimensiones.Select(d => new DimensionAnonimaIA(d.Codigo, d.Nombre, d.ValorBruto, d.Percentil, d.Descriptor)).ToList(),
        []);
}

public sealed record DimensionReporteIA(string Codigo, string Nombre, decimal ValorBruto, decimal? Percentil, string? Descriptor);

/// <summary>Contrato C-2 (proveedor: GES-03 y GES-04). Solo ids y estado, sin datos de identidad.</summary>
public interface IPostulacionLectura
{
    Task<PostulacionLecturaDto?> ObtenerAsync(Guid postulacionId, CancellationToken ct = default);

    Task<PuestoLecturaDto?> ObtenerPuestoAsync(Guid puestoId, CancellationToken ct = default) =>
        Task.FromResult<PuestoLecturaDto?>(null);
}

/// <summary>EmpresaId es null mientras Gestión no tenga empresas (GES-03).</summary>
public sealed record PostulacionLecturaDto(Guid Id, Guid PuestoId, Guid? EmpresaId, Guid CandidatoId, Guid ReclutadorId, string Estado);

/// <summary>Datos mínimos de un puesto expuestos por el contrato C-2 (GES-03).</summary>
public sealed record PuestoLecturaDto(Guid PuestoId, Guid EmpresaId, bool Activo);

/// <summary>Persistencia del informe (InformeIA): guarda cada generación y devuelve la más reciente.</summary>
public interface IInformeIARepositorio
{
    Task<InformeIAGuardado?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default);
    Task GuardarAsync(InformeIAGuardado informe, CancellationToken ct = default);
}

public sealed record InformeIAGuardado(
    Guid EvaluacionId,
    ContenidoInformeIA Contenido,
    IReadOnlyList<string> GuiaEntrevista,
    string ModeloVersion,
    int DuracionMs,
    DateTime FechaGeneracion);

/// <summary>Contrato C-1 (proveedor: GES-01): candidato que corresponde al usuario autenticado; null si no es candidato.</summary>
public interface ICandidatoDelUsuarioLectura
{
    Task<Guid?> ObtenerCandidatoIdAsync(Guid usuarioId, CancellationToken ct = default);
}

/// <summary>Persistencia del reporte devolutivo (ReporteDevolutivo): guarda cada generación; vale la más reciente.</summary>
public interface IReporteDevolutivoRepositorio
{
    Task<ReporteDevolutivoGuardado?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default);
    Task GuardarAsync(ReporteDevolutivoGuardado reporte, CancellationToken ct = default);

    /// <summary>Marca como revisado el reporte más reciente y devuelve su id; null si no hay ninguno.</summary>
    Task<Guid?> MarcarRevisadoAsync(Guid evaluacionId, CancellationToken ct = default);
}

/// <summary>Id: el de la fila, el que queda en la auditoría de la revisión y de cada consulta del candidato.</summary>
public sealed record ReporteDevolutivoGuardado(
    Guid Id,
    Guid EvaluacionId,
    ContenidoReporteIA Contenido,
    DateTime FechaGeneracion,
    bool RevisadoPorProfesional);

/// <summary>Registro de cada llamada al proveedor (SolicitudIA): solo metadatos, nunca el contenido.</summary>
public interface IRegistroSolicitudesIA
{
    /// <summary>
    /// No lanza (salvo cancelación): si el registro no se puede guardar, la implementación lo deja en el log y sigue,
    /// porque la generación del informe no depende de su registro (IA-05).
    /// </summary>
    Task RegistrarAsync(SolicitudIARegistro solicitud, CancellationToken ct = default);

    /// <summary>Resultado de la solicitud más reciente de ese tipo para la evaluación, o null si nunca se pidió.</summary>
    Task<string?> ObtenerUltimoResultadoAsync(Guid evaluacionId, TipoSalidaIA tipo, CancellationToken ct = default);
}

public sealed record SolicitudIARegistro(
    Guid Id, Guid EvaluacionId, TipoSalidaIA Tipo, DateTime FechaHora, string Resultado, string ModeloVersion, int DuracionMs);

/// <summary>Lectura de SolicitudIA para el Administrador (IA-05): una página filtrada y los totales del mismo filtro.</summary>
public interface ISolicitudesIALectura
{
    /// <summary>Página ordenada de la más reciente a la más antigua. <paramref name="pagina"/> empieza en 1.</summary>
    Task<PaginaSolicitudesIA> ConsultarAsync(FiltroSolicitudesIA filtro, int pagina, int tamanioPagina, CancellationToken ct = default);
}

/// <summary>Fechas en UTC: <see cref="Desde"/> inclusive, <see cref="Hasta"/> exclusiva. Null: sin ese límite o todos los resultados.</summary>
public sealed record FiltroSolicitudesIA(DateTime? Desde, DateTime? Hasta, string? Resultado);

/// <summary>Las solicitudes de la página y, sobre todo el filtro, la cantidad y la duración sumada por resultado.</summary>
public sealed record PaginaSolicitudesIA(IReadOnlyList<SolicitudIARegistro> Items, IReadOnlyList<TotalResultadoSolicitudIA> Totales);

public sealed record TotalResultadoSolicitudIA(string Resultado, int Cantidad, long DuracionTotalMs);

/// <summary>Valores de SolicitudIA.Resultado (ADR 0007).</summary>
public static class ResultadosSolicitudIA
{
    public const string Exitosa = "Exitosa";
    public const string Error = "Error";
    public const string Timeout = "Timeout";
    public const string ProveedorNoDisponible = "ProveedorNoDisponible";
    public const string BloqueadaAnonimizacion = "BloqueadaAnonimizacion";
    public const string RechazadaGuardarrail = "RechazadaGuardarrail";

    public static readonly IReadOnlyList<string> Todos =
        [Exitosa, Error, Timeout, ProveedorNoDisponible, BloqueadaAnonimizacion, RechazadaGuardarrail];
}

/// <summary>Fallo del proveedor ya clasificado por el adaptador. El mensaje nunca incluye la clave ni el contenido.</summary>
public sealed class FalloProveedorIAException(string resultado, string motivo) : Exception(motivo)
{
    /// <summary>Error, Timeout o ProveedorNoDisponible.</summary>
    public string Resultado { get; } = resultado;
}
