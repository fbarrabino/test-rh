using System.Text.Json;
using TestRH.Application.Persistencia;
using TestRH.Application.Psicometria;
using TestRH.Domain.Gestion;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Tests.ValidacionMotor;

/// <summary>
/// Carga los instrumentos FICTICIOS por el camino real de importación C-12 (<see cref="InstrumentoService.ImportarJsonAsync"/>):
/// misma validación y armado que en producción. El repositorio solo captura el instrumento creado.
/// </summary>
internal static class InstrumentosFicticios
{
    public static readonly string Carpeta = Path.Combine(AppContext.BaseDirectory, "ValidacionMotor");

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly Dictionary<string, Instrumento> Cache = new(StringComparer.Ordinal);
    private static readonly SemaphoreSlim Candado = new(1, 1);

    public static string RutaInstrumento(string codigo) => Path.Combine(Carpeta, "Instrumentos", $"{codigo}.json");

    public static ImportarInstrumentoRequest LeerPlantilla(string codigo)
    {
        var ruta = RutaInstrumento(codigo);
        if (!File.Exists(ruta)) throw new FileNotFoundException($"No existe el instrumento ficticio '{codigo}'.", ruta);
        return JsonSerializer.Deserialize<ImportarInstrumentoRequest>(File.ReadAllText(ruta), Json)
            ?? throw new InvalidDataException($"El archivo de '{codigo}' está vacío.");
    }

    public static async Task<Instrumento> ImportarAsync(string codigo)
    {
        await Candado.WaitAsync();
        try
        {
            if (Cache.TryGetValue(codigo, out var enCache)) return enCache;

            var repo = new RepositorioCaptura();
            var resultado = await new InstrumentoService(repo, new UnidadDirecta(), new PuestosFake()).ImportarJsonAsync(LeerPlantilla(codigo));
            if (!resultado.Exito || repo.Capturado is null)
                throw new InvalidDataException(
                    $"La importación C-12 de '{codigo}' falló: {string.Join(" | ", resultado.Errores)}");

            Cache[codigo] = repo.Capturado;
            return repo.Capturado;
        }
        finally
        {
            Candado.Release();
        }
    }

    /// <summary>La importación no usa la unidad de trabajo; esta solo ejecuta la operación.</summary>
    private sealed class UnidadDirecta : IUnidadDeTrabajo
    {
        public Task EjecutarAsync(Func<CancellationToken, Task> operacion, CancellationToken ct = default) => operacion(ct);
    }

    /// <summary>Solo lo que usa la importación: versión anterior, alta y guardado.</summary>
    private sealed class RepositorioCaptura : IPsicometriaRepositorio
    {
        public Instrumento? Capturado { get; private set; }

        public Task<int> ObtenerUltimaVersionAsync(string codigo, CancellationToken ct = default) => Task.FromResult(0);

        public Task AgregarInstrumentoAsync(Instrumento instrumento, CancellationToken ct = default)
        {
            Capturado = instrumento;
            return Task.CompletedTask;
        }

        public Task GuardarCambiosAsync(CancellationToken ct = default) => Task.CompletedTask;

        public Task<IReadOnlyList<Instrumento>> ListarInstrumentosAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Instrumento?> ObtenerInstrumentoCompletoAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Instrumento>> ObtenerInstrumentosCompletosAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> FueUsadoEnEvaluacionAsync(Guid instrumentoId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlySet<Guid>> ObtenerInstrumentosUsadosIdsAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task ReemplazarEstructuraInstrumentoAsync(Instrumento instrumento, Action poblarNuevaEstructura, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Bateria>> ListarBateriasAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Bateria?> ObtenerBateriaAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task AgregarBateriaAsync(Bateria bateria, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CandidatoAsignableDto>> ListarCandidatosAsignablesAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Candidato?> ObtenerCandidatoPorIdAsync(Guid candidatoId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Candidato?> ObtenerCandidatoPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Postulacion> ObtenerOCrearPostulacionAsync(Guid puestoId, Guid candidatoId, Guid reclutadorUsuarioId, DateTime fechaAlta, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Postulacion?> ObtenerPostulacionAsync(Guid postulacionId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Postulacion>> ListarPostulacionesDeCandidatoAsync(Guid candidatoId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> TieneConsentimientoVigenteAsync(Guid candidatoId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task RegistrarConsentimientoAsync(ConsentimientoInformado consentimiento, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Evaluacion?> ObtenerEvaluacionCompletaAsync(Guid evaluacionId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Evaluacion>> ListarEvaluacionesCompletasAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Evaluacion>> ListarEvaluacionesPorPostulacionesAsync(IReadOnlyCollection<Guid> postulacionIds, CancellationToken ct = default) => throw new NotSupportedException();
        public Task AgregarEvaluacionAsync(Evaluacion evaluacion, CancellationToken ct = default) => throw new NotSupportedException();
        public Task GuardarRespuestaAsync(Evaluacion evaluacion, Respuesta respuesta, bool esNueva, CancellationToken ct = default) => throw new NotSupportedException();
        public Task RegistrarCorreccionAsync(Evaluacion evaluacion, IReadOnlyCollection<Puntaje> puntajes, Postulacion? postulacion, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
