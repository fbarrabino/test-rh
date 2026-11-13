using TestRH.Application.Persistencia;
using TestRH.Application.Psicometria;
using TestRH.Domain.Gestion;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Tests;

// Datos ficticios. La edición de instrumentos es una sola unidad de trabajo: todo o nada (EVA-01, RNF-06).
// El repositorio falso solo "persiste" cuando la unidad confirma, igual que con la base real.
public class EdicionInstrumentoTests
{
    private readonly List<string> pasos = [];
    private readonly RepositorioFalso repo;
    private readonly UnidadDeTrabajoEspia unidad;
    private readonly InstrumentoService servicio;

    public EdicionInstrumentoTests()
    {
        repo = new RepositorioFalso(pasos);
        unidad = new UnidadDeTrabajoEspia(pasos, repo);
        servicio = new InstrumentoService(repo, unidad, new PuestosFake());
    }

    private static GuardarInstrumentoRequest Solicitud(string nombre, string enunciado, bool ordenOpcionRepetido = false, int items = 2) =>
        new(
            Codigo: "EDI-FICT",
            Nombre: nombre,
            TipoCorreccion: TiposCorreccion.SumaSimple,
            Activo: true,
            Dimensiones: [new DimensionEntradaDto("DIM", "Dimensión ficticia")],
            Items: Enumerable.Range(1, items)
                .Select(orden => new ItemEntradaDto(orden, $"{enunciado} {orden}", false,
                [
                    new OpcionEntradaDto(1, "Nunca", 1m),
                    new OpcionEntradaDto(ordenOpcionRepetido && orden == items ? 1 : 2, "Siempre", 2m),
                ]))
                .ToList(),
            Umbrales: [new UmbralValidezDto(TiposUmbralValidez.PatronLongitudMax, 3m)]);

    [Fact]
    public async Task Editar_sin_uso_reemplaza_la_estructura_en_una_sola_unidad_que_confirma()
    {
        repo.Preparar(usado: false);

        var r = await servicio.EditarAsync(repo.Instrumento.Id, Solicitud("Nombre editado", "Enunciado editado", items: 3));

        Assert.True(r.Exito);
        Assert.Equal(["unidad:inicio", "repo:reemplazar", "unidad:commit"], pasos);
        Assert.Equal(1, unidad.Commits);
        Assert.Equal(0, repo.GuardadosFueraDeLaUnidad);
        Assert.Equal(("Nombre editado", 3), (repo.NombrePersistido, repo.ItemsPersistidos));
        Assert.Equal(1, r.Valor!.Version);
    }

    [Fact]
    public async Task Si_la_edicion_falla_a_mitad_se_deshace_y_el_instrumento_queda_como_estaba()
    {
        repo.Preparar(usado: false);

        // La solicitud es válida, pero el dominio rechaza la opción repetida al reconstruir el último ítem.
        var r = await servicio.EditarAsync(repo.Instrumento.Id, Solicitud("Nombre que no debe quedar", "No debe quedar", ordenOpcionRepetido: true, items: 3));

        Assert.False(r.Exito);
        Assert.Contains(r.Errores, e => e.Contains("ya tiene una opción con orden 1"));
        Assert.Equal(["unidad:inicio", "repo:reemplazar", "unidad:rollback"], pasos);
        Assert.Equal(0, unidad.Commits);
        Assert.Equal(0, repo.GuardadosFueraDeLaUnidad);
        Assert.Equal(("Cuestionario Ficticio Original", 2), (repo.NombrePersistido, repo.ItemsPersistidos));
    }

    [Fact]
    public async Task Editar_una_version_usada_crea_la_nueva_version_dentro_de_la_unidad()
    {
        repo.Preparar(usado: true);

        var r = await servicio.EditarAsync(repo.Instrumento.Id, Solicitud("Versión nueva", "Enunciado nuevo"));

        Assert.True(r.Exito);
        Assert.Equal(2, r.Valor!.Version);
        Assert.Equal(["unidad:inicio", "repo:agregar", "unidad:commit"], pasos);
        Assert.Equal(0, repo.GuardadosFueraDeLaUnidad);
        Assert.Equal(("Cuestionario Ficticio Original", 2), (repo.NombrePersistido, repo.ItemsPersistidos)); // la v1 no se toca
        Assert.Single(repo.AgregadosPersistidos);
    }

    [Fact]
    public async Task Si_falla_al_crear_la_version_nueva_no_se_agrega_nada()
    {
        repo.Preparar(usado: true);

        var r = await servicio.EditarAsync(repo.Instrumento.Id, Solicitud("Versión nueva", "Enunciado nuevo", ordenOpcionRepetido: true));

        Assert.False(r.Exito);
        Assert.Equal(["unidad:inicio", "unidad:rollback"], pasos);
        Assert.Empty(repo.AgregadosPersistidos);
    }

    [Fact]
    public async Task Una_solicitud_invalida_o_un_instrumento_inexistente_no_abren_la_unidad()
    {
        repo.Preparar(usado: false);

        var invalida = await servicio.EditarAsync(repo.Instrumento.Id, Solicitud("", "Enunciado"));
        var inexistente = await servicio.EditarAsync(Guid.NewGuid(), Solicitud("Nombre", "Enunciado"));

        Assert.False(invalida.Exito);
        Assert.Equal(["El instrumento no existe."], inexistente.Errores);
        Assert.Empty(pasos);
    }

    // ---------- Dobles ----------

    private sealed class UnidadDeTrabajoEspia(List<string> pasos, RepositorioFalso repo) : IUnidadDeTrabajo
    {
        public int Commits { get; private set; }

        public async Task EjecutarAsync(Func<CancellationToken, Task> operacion, CancellationToken ct = default)
        {
            pasos.Add("unidad:inicio");
            try
            {
                await operacion(ct);
            }
            catch
            {
                pasos.Add("unidad:rollback");
                repo.Descartar();
                throw;
            }

            Commits++;
            pasos.Add("unidad:commit");
            repo.Confirmar();
        }
    }

    private sealed class RepositorioFalso(List<string> pasos) : IPsicometriaRepositorio
    {
        private readonly List<Instrumento> agregadosPendientes = [];

        public Instrumento Instrumento { get; private set; } = null!;
        public bool Usado { get; private set; }
        public string NombrePersistido { get; private set; } = "";
        public int ItemsPersistidos { get; private set; }
        public List<Instrumento> AgregadosPersistidos { get; } = [];
        public int GuardadosFueraDeLaUnidad { get; private set; }

        public void Preparar(bool usado)
        {
            Usado = usado;
            Instrumento = Instrumento.Crear("EDI-FICT", "Cuestionario Ficticio Original", 1, TiposCorreccion.SumaSimple);
            var dim = Instrumento.AgregarDimension("DIM", "Dimensión ficticia");
            for (var orden = 1; orden <= 2; orden++)
            {
                var item = Instrumento.AgregarItem(orden, $"Enunciado original {orden}");
                item.AgregarOpcion(1, "Nunca", 1m);
                item.AgregarOpcion(2, "Siempre", 2m);
                item.AgregarClave(dim.Id);
            }
            Confirmar();
        }

        public void Confirmar()
        {
            NombrePersistido = Instrumento.Nombre;
            ItemsPersistidos = Instrumento.Items.Count;
            AgregadosPersistidos.AddRange(agregadosPendientes);
            agregadosPendientes.Clear();
        }

        public void Descartar() => agregadosPendientes.Clear();

        public Task<Instrumento?> ObtenerInstrumentoCompletoAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(id == Instrumento.Id ? Instrumento : null);

        public Task<bool> FueUsadoEnEvaluacionAsync(Guid instrumentoId, CancellationToken ct = default) => Task.FromResult(Usado);

        public Task<int> ObtenerUltimaVersionAsync(string codigo, CancellationToken ct = default) => Task.FromResult(Instrumento.Version);

        public Task AgregarInstrumentoAsync(Instrumento instrumento, CancellationToken ct = default)
        {
            pasos.Add("repo:agregar");
            agregadosPendientes.Add(instrumento);
            return Task.CompletedTask;
        }

        public Task ReemplazarEstructuraInstrumentoAsync(Instrumento instrumento, Action poblarNuevaEstructura, CancellationToken ct = default)
        {
            pasos.Add("repo:reemplazar");
            instrumento.LimpiarEstructura();
            poblarNuevaEstructura();
            return Task.CompletedTask;
        }

        public Task GuardarCambiosAsync(CancellationToken ct = default)
        {
            GuardadosFueraDeLaUnidad++;
            return Task.CompletedTask;
        }

        // No los usa la edición.
        public Task<IReadOnlyList<Instrumento>> ListarInstrumentosAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Instrumento>> ObtenerInstrumentosCompletosAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlySet<Guid>> ObtenerInstrumentosUsadosIdsAsync(CancellationToken ct = default) => throw new NotSupportedException();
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
