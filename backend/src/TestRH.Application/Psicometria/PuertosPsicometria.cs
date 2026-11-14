using TestRH.Domain.Gestion;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Psicometria;

/// <summary>Contrato C-8: catálogo de dimensiones vigentes expuesto al módulo de Gestión.</summary>
public interface ICatalogoInstrumentos
{
    Task<IReadOnlyList<InstrumentoCatalogoDto>> ListarCatalogoVigenteAsync(CancellationToken ct = default);
    Task<bool> ExisteDimensionVigenteAsync(string instrumentoCodigo, string dimensionCodigo, CancellationToken ct = default);
}

/// <summary>Contrato C-10: lectura del estado de evaluaciones de una postulación.</summary>
/// <summary>Contrato C-2: consulta de puestos de Gestión (sin FK entre esquemas; INT-01 activa las claves).</summary>
public interface IContratoPuestos
{
    Task<bool> ExistePuestoAsync(Guid puestoId, CancellationToken ct = default);
}

public interface IEstadoEvaluacionLectura
{
    Task<IReadOnlyList<EstadoEvaluacionPostulacionDto>> ObtenerPorPostulacionAsync(Guid postulacionId, CancellationToken ct = default);
    Task<Guid?> ObtenerPostulacionDeEvaluacionAsync(Guid evaluacionId, CancellationToken ct = default);
    Task<bool> EsAutodesbloqueadaAsync(Guid evaluacionId, CancellationToken ct = default) => Task.FromResult(false);
}

/// <summary>Repositorio del módulo de Psicometría y vínculo con Gestión. La atomicidad la da IUnidadDeTrabajo.</summary>
public interface IPsicometriaRepositorio
{
    // Instrumentos
    Task<IReadOnlyList<Instrumento>> ListarInstrumentosAsync(CancellationToken ct = default);
    Task<Instrumento?> ObtenerInstrumentoCompletoAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Instrumento>> ObtenerInstrumentosCompletosAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    Task<int> ObtenerUltimaVersionAsync(string codigo, CancellationToken ct = default);
    Task<bool> FueUsadoEnEvaluacionAsync(Guid instrumentoId, CancellationToken ct = default);
    Task<IReadOnlySet<Guid>> ObtenerInstrumentosUsadosIdsAsync(CancellationToken ct = default);
    Task AgregarInstrumentoAsync(Instrumento instrumento, CancellationToken ct = default);
    Task ReemplazarEstructuraInstrumentoAsync(Instrumento instrumento, Action poblarNuevaEstructura, CancellationToken ct = default);

    // Baterías
    Task<IReadOnlyList<Bateria>> ListarBateriasAsync(CancellationToken ct = default);
    Task<Bateria?> ObtenerBateriaAsync(Guid id, CancellationToken ct = default);
    Task AgregarBateriaAsync(Bateria bateria, CancellationToken ct = default);

    // Candidatos, Postulaciones y Consentimientos (esquema gestion)
    Task<IReadOnlyList<CandidatoAsignableDto>> ListarCandidatosAsignablesAsync(CancellationToken ct = default);
    Task<Candidato?> ObtenerCandidatoPorIdAsync(Guid candidatoId, CancellationToken ct = default);
    Task<Candidato?> ObtenerCandidatoPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct = default);
    Task<Postulacion> ObtenerOCrearPostulacionAsync(Guid puestoId, Guid candidatoId, Guid reclutadorUsuarioId, DateTime fechaAlta, CancellationToken ct = default);
    Task<Postulacion?> ObtenerPostulacionAsync(Guid postulacionId, CancellationToken ct = default);
    Task<IReadOnlyList<Postulacion>> ListarPostulacionesDeCandidatoAsync(Guid candidatoId, CancellationToken ct = default);
    Task<bool> TieneConsentimientoVigenteAsync(Guid candidatoId, CancellationToken ct = default);
    Task RegistrarConsentimientoAsync(ConsentimientoInformado consentimiento, CancellationToken ct = default);

    // Evaluaciones
    Task<Evaluacion?> ObtenerEvaluacionCompletaAsync(Guid evaluacionId, CancellationToken ct = default);
    Task<IReadOnlyList<Evaluacion>> ListarEvaluacionesCompletasAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Evaluacion>> ListarEvaluacionesPorPostulacionesAsync(IReadOnlyCollection<Guid> postulacionIds, CancellationToken ct = default);
    Task AgregarEvaluacionAsync(Evaluacion evaluacion, CancellationToken ct = default);
    Task GuardarRespuestaAsync(Evaluacion evaluacion, Respuesta respuesta, bool esNueva, CancellationToken ct = default);
    /// <summary>Deja la corrección pendiente de guardar; debe llamarse dentro de IUnidadDeTrabajo.</summary>
    Task RegistrarCorreccionAsync(Evaluacion evaluacion, IReadOnlyCollection<Puntaje> puntajes, Postulacion? postulacion, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}

/// <summary>Repositorio de resultados de validez (RF-07). La atomicidad la da IUnidadDeTrabajo.</summary>
public interface IResultadoValidezRepositorio
{
    /// <summary>
    /// Deja pendientes los resultados de la evaluación y quita los que hubiera antes, así nunca se duplican.
    /// Debe llamarse dentro de IUnidadDeTrabajo.
    /// </summary>
    Task ReemplazarAsync(Guid evaluacionId, IReadOnlyCollection<ResultadoValidez> resultados, CancellationToken ct = default);

    Task<IReadOnlyList<ResultadoValidez>> ListarPorEvaluacionAsync(Guid evaluacionId, CancellationToken ct = default);

    /// <summary>Ids de las evaluaciones indicadas que tienen al menos un resultado marcado.</summary>
    Task<IReadOnlySet<Guid>> EvaluacionesConMarcasAsync(IReadOnlyCollection<Guid> evaluacionIds, CancellationToken ct = default);
}
