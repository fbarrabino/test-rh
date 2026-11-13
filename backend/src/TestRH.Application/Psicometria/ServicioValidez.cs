using TestRH.Domain.Psicometria;

namespace TestRH.Application.Psicometria;

/// <summary>
/// Arma la cadena de detectores de validez con los eslabones registrados (en orden de registro) y la ejecuta
/// por cada instrumento de la evaluación (RF-07, RNF-06 Chain of Responsibility, ADR 0006).
/// Agregar un detector es una clase que implementa <see cref="IDetectorValidez"/> y un registro más.
/// La validez es informativa: marca para revisión profesional y nunca impide el envío definitivo.
/// </summary>
public sealed class ServicioValidez(IEnumerable<IDetectorValidez> detectores, IResultadoValidezRepositorio repo)
{
    private readonly IReadOnlyList<IDetectorValidez> eslabones = detectores.ToList();

    /// <summary>
    /// Ejecuta la cadena una vez por instrumento, en el orden de la evaluación. Nunca lanza: si la cadena
    /// entera falla para un instrumento, ese instrumento queda sin resultados y la evaluación sigue su curso.
    /// </summary>
    public IReadOnlyList<ResultadoValidez> Evaluar(Evaluacion evaluacion, IReadOnlyList<Instrumento> instrumentosEnOrden)
    {
        ArgumentNullException.ThrowIfNull(evaluacion);
        ArgumentNullException.ThrowIfNull(instrumentosEnOrden);

        IDetectorValidez? primero;
        try
        {
            primero = CadenaDetectoresValidez.Enlazar(eslabones);
        }
        catch (Exception)
        {
            return [];
        }

        var resultados = new List<ResultadoValidez>();
        foreach (var instrumento in instrumentosEnOrden)
        {
            try
            {
                var contexto = ContextoValidez.Crear(instrumento, evaluacion.Respuestas);
                var detecciones = CadenaDetectoresValidez.Ejecutar(primero, contexto)
                    .OrderBy(d => d.Detector, StringComparer.Ordinal)
                    .Select(d => ResultadoValidez.Crear(
                        evaluacion.Id,
                        d.Detector,
                        d.Valor,
                        d.Umbral,
                        d.Marcado,
                        $"Instrumento {instrumento.Codigo} v{instrumento.Version}. {d.Detalle}"))
                    .ToList();
                resultados.AddRange(detecciones);
            }
            catch (Exception)
            {
                // Validez informativa: una falla de la cadena no corta la corrección ni el envío.
            }
        }

        return resultados;
    }

    /// <summary>Evalúa y deja los resultados pendientes de guardar. Debe llamarse dentro de IUnidadDeTrabajo.</summary>
    public async Task<IReadOnlyList<ResultadoValidez>> EvaluarYRegistrarAsync(
        Evaluacion evaluacion,
        IReadOnlyList<Instrumento> instrumentosEnOrden,
        CancellationToken ct = default)
    {
        var resultados = Evaluar(evaluacion, instrumentosEnOrden);
        await repo.ReemplazarAsync(evaluacion.Id, resultados, ct);
        return resultados;
    }

    public Task<IReadOnlyList<ResultadoValidez>> ListarAsync(Guid evaluacionId, CancellationToken ct = default) =>
        repo.ListarPorEvaluacionAsync(evaluacionId, ct);

    public Task<IReadOnlySet<Guid>> EvaluacionesConMarcasAsync(IReadOnlyCollection<Guid> evaluacionIds, CancellationToken ct = default) =>
        evaluacionIds.Count == 0
            ? Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid>())
            : repo.EvaluacionesConMarcasAsync(evaluacionIds, ct);
}
