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

/// <summary>Registro de cada llamada al proveedor (SolicitudIA): solo metadatos. Se completa en IA-05.</summary>
public interface IRegistroSolicitudesIA
{
    Task RegistrarAsync(SolicitudIARegistro solicitud, CancellationToken ct = default);
}

public sealed record SolicitudIARegistro(Guid Id, Guid EvaluacionId, DateTime FechaHora, string Resultado, string ModeloVersion, int DuracionMs);

/// <summary>Valores de SolicitudIA.Resultado (ADR 0007).</summary>
public static class ResultadosSolicitudIA
{
    public const string Exitosa = "Exitosa";
    public const string Error = "Error";
    public const string Timeout = "Timeout";
    public const string ProveedorNoDisponible = "ProveedorNoDisponible";
    public const string BloqueadaAnonimizacion = "BloqueadaAnonimizacion";
    public const string RechazadaGuardarrail = "RechazadaGuardarrail";
}

/// <summary>Fallo del proveedor ya clasificado por el adaptador. El mensaje nunca incluye la clave ni el contenido.</summary>
public sealed class FalloProveedorIAException(string resultado, string motivo) : Exception(motivo)
{
    /// <summary>Error, Timeout o ProveedorNoDisponible.</summary>
    public string Resultado { get; } = resultado;
}
