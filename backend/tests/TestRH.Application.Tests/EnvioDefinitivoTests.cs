using TestRH.Application.Auditoria;
using TestRH.Application.Persistencia;
using TestRH.Application.Psicometria;
using TestRH.Domain.Gestion;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Tests;

// Datos ficticios. Envío definitivo atómico con unidad de trabajo (EVA-04, RNF-06).
// InMemory ignora transacciones: la atomicidad se prueba con un doble que registra commit y rollback.
public class EnvioDefinitivoTests
{
    private static readonly DateTime Ahora = new(2026, 11, 12, 15, 0, 0, DateTimeKind.Utc);

    private readonly List<string> pasos = [];
    private readonly RepositorioFalso repo;
    private readonly AuditoriaEspia auditoria;
    private readonly UnidadDeTrabajoEspia unidad;

    public EnvioDefinitivoTests()
    {
        repo = new RepositorioFalso(pasos);
        auditoria = new AuditoriaEspia(pasos);
        unidad = new UnidadDeTrabajoEspia(pasos, repo);
    }

    private EvaluacionService Servicio(ICorrectorFactory? factory = null, IEnumerable<IDetectorValidez>? detectores = null) =>
        new(repo, factory ?? CorrectorFactory.PorDefecto(), unidad, auditoria,
            new ServicioValidez(detectores ?? CadenaDetectoresValidez.PorDefecto(), repo), new RelojFijo(Ahora));

    [Fact]
    public async Task Envio_exitoso_confirma_cierre_puntajes_y_auditoria_en_una_sola_unidad()
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: true);

        var r = await Servicio().EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);

        Assert.True(r!.Exito);
        Assert.Equal(EstadosEvaluacion.Corregida, r.Valor!.Estado);
        Assert.Equal(["unidad:inicio", "repo:correccion", "repo:validez", $"auditoria:{EvaluacionService.AccionEnvioDefinitivo}", "unidad:commit"], pasos);
        Assert.Equal(EstadosEvaluacion.Corregida, repo.EstadoPersistido);
        Assert.Equal(Postulacion.Evaluada, repo.EstadoPostulacionPersistido);
        Assert.Equal(4, repo.PuntajesPersistidos.Count); // 2 ítems + 1 dimensión + 1 total
        var registro = Assert.Single(auditoria.Registros);
        Assert.Equal(("Evaluacion", repo.Evaluacion.Id), (registro.Entidad, registro.EntidadId));
        Assert.Equal("Estado=Corregida; Puntajes=4", registro.Detalle);
    }

    [Fact]
    public async Task Si_la_correccion_lanza_no_se_confirma_nada_y_la_evaluacion_queda_en_curso()
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: true);

        var r = await Servicio(new FactoryQueFalla()).EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);

        Assert.False(r!.Exito);
        Assert.Contains("Falla ficticia del motor.", r.Errores);
        Assert.Equal(["unidad:inicio", "unidad:rollback"], pasos);
        Assert.Equal(0, unidad.Commits);
        Assert.Equal(EstadosEvaluacion.EnCurso, repo.EstadoPersistido);
        Assert.Equal(Postulacion.EnEvaluacion, repo.EstadoPostulacionPersistido);
        Assert.Empty(repo.PuntajesPersistidos);
        Assert.Empty(auditoria.Registros);
    }

    [Fact]
    public async Task Con_un_item_sin_responder_el_motor_rechaza_y_se_deshace_todo()
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: false);

        var r = await Servicio().EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);

        Assert.False(r!.Exito);
        Assert.Equal(["unidad:inicio", "unidad:rollback"], pasos);
        Assert.Equal(EstadosEvaluacion.EnCurso, repo.EstadoPersistido);
        Assert.Empty(repo.PuntajesPersistidos);
    }

    [Fact]
    public async Task Si_la_auditoria_falla_despues_de_corregir_se_deshacen_los_puntajes_y_el_cierre()
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: true);
        auditoria.Fallar = true;

        var r = await Servicio().EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);

        Assert.False(r!.Exito);
        Assert.Equal(["unidad:inicio", "repo:correccion", "repo:validez", "auditoria:falla", "unidad:rollback"], pasos);
        Assert.Equal(0, unidad.Commits);
        Assert.Equal(EstadosEvaluacion.EnCurso, repo.EstadoPersistido);
        Assert.Equal(Postulacion.EnEvaluacion, repo.EstadoPostulacionPersistido);
        Assert.Empty(repo.PuntajesPersistidos);
        Assert.Empty(repo.ValidezPersistida);
    }

    [Fact]
    public async Task Un_error_inesperado_tambien_deshace_y_se_propaga()
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: true);
        auditoria.Excepcion = new TimeoutException("Falla ficticia de infraestructura.");

        await Assert.ThrowsAsync<TimeoutException>(() => Servicio().EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id));

        Assert.Equal(1, unidad.Rollbacks);
        Assert.Equal(0, unidad.Commits);
        Assert.Equal(EstadosEvaluacion.EnCurso, repo.EstadoPersistido);
        Assert.Empty(repo.PuntajesPersistidos);
    }

    [Fact]
    public async Task El_reenvio_de_una_evaluacion_corregida_es_idempotente_y_no_duplica_puntajes_ni_auditoria()
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: true);
        var servicio = Servicio();

        var primero = await servicio.EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);
        var segundo = await servicio.EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);

        Assert.True(primero!.Exito);
        Assert.True(segundo!.Exito);
        Assert.Equal(EstadosEvaluacion.Corregida, segundo.Valor!.Estado);
        Assert.Equal(1, unidad.Commits);
        Assert.Single(auditoria.Registros);
        Assert.Equal(4, repo.PuntajesPersistidos.Count);
        Assert.Equal(4, repo.ValidezPersistida.Count); // un resultado por detector, sin duplicar
    }

    // ---------- Validez (EVA-05, RF-07) ----------

    [Fact]
    public async Task El_envio_ejecuta_la_cadena_despues_de_corregir_y_persiste_un_resultado_por_detector()
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: true);

        var r = await Servicio().EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);

        Assert.True(r!.Exito);
        Assert.Equal(
            [CodigosDetectorValidez.ConsistenciaInterna, CodigosDetectorValidez.DeseabilidadSocial, CodigosDetectorValidez.Latencia, CodigosDetectorValidez.PatronMecanico],
            repo.ValidezPersistida.Select(v => v.Detector).Order(StringComparer.Ordinal));
        Assert.All(repo.ValidezPersistida, v => Assert.Equal(repo.Evaluacion.Id, v.EvaluacionId));
        Assert.All(repo.ValidezPersistida, v => Assert.False(v.Marcado)); // el instrumento no define umbrales
        var estado = Assert.Single(await Servicio().ObtenerPorPostulacionAsync(repo.Postulacion.Id));
        Assert.False(estado.TieneMarcasValidez);
    }

    [Fact]
    public async Task Con_un_detector_marcado_TieneMarcasValidez_pasa_a_true_y_la_evaluacion_igual_se_corrige()
    {
        // Respuestas: opción 2 y luego opción 1 → alternancia de 2 ítems, mayor que el umbral ficticio 1.
        repo.PrepararEvaluacionEnCurso(responderTodo: true, umbralPatron: 1m);
        var servicio = Servicio();
        var antes = Assert.Single(await servicio.ObtenerPorPostulacionAsync(repo.Postulacion.Id));
        Assert.False(antes.TieneMarcasValidez);

        var r = await servicio.EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);

        Assert.True(r!.Exito);
        Assert.Equal(EstadosEvaluacion.Corregida, repo.EstadoPersistido);
        Assert.Equal(4, repo.PuntajesPersistidos.Count);
        var patron = Assert.Single(repo.ValidezPersistida, v => v.Marcado);
        Assert.Equal(CodigosDetectorValidez.PatronMecanico, patron.Detector);
        Assert.Equal((2m, 1m), (patron.Valor, patron.Umbral));
        var despues = Assert.Single(await servicio.ObtenerPorPostulacionAsync(repo.Postulacion.Id));
        Assert.True(despues.TieneMarcasValidez);
    }

    [Fact]
    public async Task Si_la_cadena_entera_falla_la_evaluacion_igual_se_corrige_y_se_envia()
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: true);

        var r = await Servicio(detectores: [new EslabonQueRompeLaCadena()])
            .EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);

        Assert.True(r!.Exito);
        Assert.Equal(1, unidad.Commits);
        Assert.Equal(EstadosEvaluacion.Corregida, repo.EstadoPersistido);
        Assert.Equal(4, repo.PuntajesPersistidos.Count);
        Assert.Empty(repo.ValidezPersistida);
        Assert.Single(auditoria.Registros);
    }

    [Fact]
    public async Task Enviar_una_evaluacion_completada_se_rechaza_sin_confirmar()
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: true);
        repo.Evaluacion.MarcarCompletada(Ahora);

        var r = await Servicio().EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);

        Assert.False(r!.Exito);
        Assert.Contains(r.Errores, e => e.Contains("Completada") && e.Contains("Enviar"));
        Assert.Equal(0, unidad.Commits);
        Assert.Empty(auditoria.Registros);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Responder_una_evaluacion_completada_o_corregida_se_rechaza(bool corregida)
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: true);
        var servicio = Servicio();
        if (corregida) await servicio.EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);
        else repo.Evaluacion.MarcarCompletada(Ahora);
        var estadoAntes = repo.Evaluacion.Estado;
        var guardadosAntes = repo.Guardados;

        var r = await servicio.GuardarRespuestaAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id,
            new GuardarRespuestaRequest(repo.Item1.Id, repo.Item1.Opciones[0].Id, 900));

        Assert.False(r!.Exito);
        Assert.Contains(r.Errores, e => e.Contains("Responder"));
        Assert.Equal(estadoAntes, repo.Evaluacion.Estado);
        Assert.Equal(guardadosAntes, repo.Guardados);
    }

    [Fact]
    public async Task Otro_candidato_no_puede_enviar_una_evaluacion_ajena()
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: true);

        var r = await Servicio().EnviarYCorregirAsync(Guid.NewGuid(), repo.Evaluacion.Id);

        Assert.Null(r);
        Assert.Empty(pasos);
    }

    // ---------- Dobles ----------

    private sealed class UnidadDeTrabajoEspia(List<string> pasos, RepositorioFalso repo) : IUnidadDeTrabajo
    {
        public int Commits { get; private set; }
        public int Rollbacks { get; private set; }

        public async Task EjecutarAsync(Func<CancellationToken, Task> operacion, CancellationToken ct = default)
        {
            pasos.Add("unidad:inicio");
            try
            {
                await operacion(ct);
            }
            catch
            {
                Rollbacks++;
                pasos.Add("unidad:rollback");
                repo.Descartar();
                throw;
            }

            Commits++;
            pasos.Add("unidad:commit");
            repo.Confirmar();
        }
    }

    private sealed class AuditoriaEspia(List<string> pasos) : IAuditoriaRegistro
    {
        public bool Fallar { get; set; }
        public Exception? Excepcion { get; set; }
        public List<(string Accion, string Entidad, Guid EntidadId, string Detalle)> Registros { get; } = [];

        public Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default)
        {
            if (Excepcion is not null) throw Excepcion;
            if (Fallar)
            {
                pasos.Add("auditoria:falla");
                throw new InvalidOperationException("Falla ficticia de auditoría.");
            }

            pasos.Add($"auditoria:{accion}");
            Registros.Add((accion, entidad, entidadId, detalle));
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task La_validez_la_ve_el_reclutador_de_la_postulacion_y_el_administrador_pero_no_otro_reclutador()
    {
        repo.PrepararEvaluacionEnCurso(responderTodo: true, umbralPatron: 1m);
        var servicio = Servicio();
        await servicio.EnviarYCorregirAsync(repo.UsuarioCandidatoId, repo.Evaluacion.Id);

        var duenio = await servicio.ObtenerValidezAsync(repo.Postulacion.ReclutadorId, esAdministrador: false, repo.Evaluacion.Id);
        var admin = await servicio.ObtenerValidezAsync(Guid.NewGuid(), esAdministrador: true, repo.Evaluacion.Id);
        var ajeno = await servicio.ObtenerValidezAsync(Guid.NewGuid(), esAdministrador: false, repo.Evaluacion.Id);
        var inexistente = await servicio.ObtenerValidezAsync(repo.Postulacion.ReclutadorId, esAdministrador: false, Guid.NewGuid());

        Assert.NotNull(duenio);
        Assert.True(duenio.TieneMarcasValidez);
        Assert.Equal(4, duenio.Resultados.Count);
        Assert.Equal(EvaluacionService.AvisoValidez, duenio.Aviso);
        Assert.Equal(duenio.Resultados, admin!.Resultados);
        Assert.Null(ajeno);
        Assert.Null(inexistente);
    }

    /// <summary>Eslabón que no hereda del esqueleto y lanza al procesar: rompe la cadena entera.</summary>
    private sealed class EslabonQueRompeLaCadena : IDetectorValidez
    {
        public string Codigo => "ROMPE_FICTICIO";
        public IDetectorValidez? Siguiente { get; private set; }
        public void EnlazarSiguiente(IDetectorValidez? siguiente) => Siguiente = siguiente;
        public void Procesar(ContextoValidez contexto, ICollection<ResultadoDeteccion> resultados) =>
            throw new InvalidOperationException("Falla ficticia de la cadena.");
    }

    private sealed class FactoryQueFalla : ICorrectorFactory
    {
        public ICorrectorStrategy Resolver(string tipoCorreccion) => new EstrategiaQueFalla();

        private sealed class EstrategiaQueFalla : ICorrectorStrategy
        {
            public string TipoCorreccion => "FALLA";

            public ResultadoCorreccion Corregir(Guid evaluacionId, Instrumento instrumento, IReadOnlyCollection<RespuestaEntrada> respuestas, DateTime fechaCalculo) =>
                throw new InvalidOperationException("Falla ficticia del motor.");
        }
    }

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }

    /// <summary>
    /// Repositorio en memoria. Lo que hace la operación queda pendiente; solo pasa a "persistido"
    /// cuando la unidad de trabajo confirma, igual que con la base real.
    /// </summary>
    private sealed class RepositorioFalso(List<string> pasos) : IPsicometriaRepositorio, IResultadoValidezRepositorio
    {
        private readonly List<Puntaje> pendientes = [];
        private (Guid EvaluacionId, List<ResultadoValidez> Resultados)? validezPendiente;

        public Guid UsuarioCandidatoId { get; } = Guid.NewGuid();
        public Candidato Candidato { get; private set; } = null!;
        public Postulacion Postulacion { get; private set; } = null!;
        public Instrumento Instrumento { get; private set; } = null!;
        public Item Item1 { get; private set; } = null!;
        public Evaluacion Evaluacion { get; private set; } = null!;

        public string EstadoPersistido { get; private set; } = "";
        public string EstadoPostulacionPersistido { get; private set; } = "";
        public List<Puntaje> PuntajesPersistidos { get; } = [];
        public List<ResultadoValidez> ValidezPersistida { get; } = [];
        public int Guardados { get; private set; }

        public void PrepararEvaluacionEnCurso(bool responderTodo, decimal? umbralPatron = null)
        {
            Candidato = Candidato.Registrar(UsuarioCandidatoId, "Ficticia", "Prueba");
            Postulacion = Postulacion.Crear(Bateria.PuestoGeneralId, Candidato.Id, Guid.NewGuid(), Ahora);

            Instrumento = Instrumento.Crear("ENV-FICT", "Instrumento Ficticio", 1, TiposCorreccion.SumaSimple);
            var dim = Instrumento.AgregarDimension("DIM1", "Dimensión Ficticia");
            dim.AgregarBaremo(0m, 8m, 50m, "Medio");
            Item1 = Instrumento.AgregarItem(1, "Enunciado ficticio 1");
            Item1.AgregarOpcion(1, "Nunca", 1m);
            Item1.AgregarOpcion(2, "Siempre", 4m);
            Item1.AgregarClave(dim.Id);
            var item2 = Instrumento.AgregarItem(2, "Enunciado ficticio 2");
            item2.AgregarOpcion(1, "Nunca", 1m);
            item2.AgregarOpcion(2, "Siempre", 4m);
            item2.AgregarClave(dim.Id);
            if (umbralPatron is { } u) Instrumento.AgregarUmbral(TiposUmbralValidez.PatronLongitudMax, u);

            Evaluacion = Evaluacion.Asignar(Postulacion.Id, Guid.NewGuid(), [(Instrumento.Id, 1)], Ahora);
            Evaluacion.Iniciar(Ahora);
            Evaluacion.RegistrarRespuesta(Item1.Id, Item1.Opciones[1].Id, 700, Ahora);
            if (responderTodo) Evaluacion.RegistrarRespuesta(item2.Id, item2.Opciones[0].Id, 650, Ahora);

            EstadoPersistido = Evaluacion.Estado;
            EstadoPostulacionPersistido = Postulacion.Estado;
        }

        public void Confirmar()
        {
            EstadoPersistido = Evaluacion.Estado;
            EstadoPostulacionPersistido = Postulacion.Estado;
            PuntajesPersistidos.AddRange(pendientes);
            pendientes.Clear();
            if (validezPendiente is { } v)
            {
                ValidezPersistida.RemoveAll(r => r.EvaluacionId == v.EvaluacionId);
                ValidezPersistida.AddRange(v.Resultados);
                validezPendiente = null;
            }
        }

        public void Descartar()
        {
            pendientes.Clear();
            validezPendiente = null;
        }

        public Task ReemplazarAsync(Guid evaluacionId, IReadOnlyCollection<ResultadoValidez> resultados, CancellationToken ct = default)
        {
            pasos.Add("repo:validez");
            validezPendiente = (evaluacionId, resultados.ToList());
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ResultadoValidez>> ListarPorEvaluacionAsync(Guid evaluacionId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ResultadoValidez>>(ValidezPersistida.Where(r => r.EvaluacionId == evaluacionId).ToList());

        public Task<IReadOnlySet<Guid>> EvaluacionesConMarcasAsync(IReadOnlyCollection<Guid> evaluacionIds, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlySet<Guid>>(ValidezPersistida
                .Where(r => r.Marcado && evaluacionIds.Contains(r.EvaluacionId))
                .Select(r => r.EvaluacionId)
                .ToHashSet());

        public Task<IReadOnlyList<Evaluacion>> ListarEvaluacionesPorPostulacionesAsync(IReadOnlyCollection<Guid> postulacionIds, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Evaluacion>>(postulacionIds.Contains(Evaluacion.PostulacionId) ? [Evaluacion] : []);

        public Task<Candidato?> ObtenerCandidatoPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct = default) =>
            Task.FromResult(usuarioId == UsuarioCandidatoId ? Candidato : null);

        public Task<Evaluacion?> ObtenerEvaluacionCompletaAsync(Guid evaluacionId, CancellationToken ct = default) =>
            Task.FromResult(evaluacionId == Evaluacion.Id ? Evaluacion : null);

        public Task<Postulacion?> ObtenerPostulacionAsync(Guid postulacionId, CancellationToken ct = default) =>
            Task.FromResult(postulacionId == Postulacion.Id ? Postulacion : null);

        public Task<Bateria?> ObtenerBateriaAsync(Guid id, CancellationToken ct = default) => Task.FromResult<Bateria?>(null);

        public Task<IReadOnlyList<Instrumento>> ObtenerInstrumentosCompletosAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Instrumento>>(ids.Contains(Instrumento.Id) ? [Instrumento] : []);

        public Task RegistrarCorreccionAsync(Evaluacion evaluacion, IReadOnlyCollection<Puntaje> puntajes, Postulacion? postulacion, CancellationToken ct = default)
        {
            pasos.Add("repo:correccion");
            evaluacion.RegistrarCorreccion(puntajes, Ahora);
            pendientes.AddRange(puntajes);
            postulacion?.MarcarEvaluada();
            return Task.CompletedTask;
        }

        public Task GuardarRespuestaAsync(Evaluacion evaluacion, Respuesta respuesta, bool esNueva, CancellationToken ct = default) => Task.CompletedTask;

        public Task GuardarCambiosAsync(CancellationToken ct = default)
        {
            Guardados++;
            return Task.CompletedTask;
        }

        // No los usa el envío definitivo.
        public Task<IReadOnlyList<Instrumento>> ListarInstrumentosAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Instrumento?> ObtenerInstrumentoCompletoAsync(Guid id, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<int> ObtenerUltimaVersionAsync(string codigo, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> FueUsadoEnEvaluacionAsync(Guid instrumentoId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlySet<Guid>> ObtenerInstrumentosUsadosIdsAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task AgregarInstrumentoAsync(Instrumento instrumento, CancellationToken ct = default) => throw new NotSupportedException();
        public Task ReemplazarEstructuraInstrumentoAsync(Instrumento instrumento, Action poblarNuevaEstructura, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Bateria>> ListarBateriasAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task AgregarBateriaAsync(Bateria bateria, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<CandidatoAsignableDto>> ListarCandidatosAsignablesAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<Candidato?> ObtenerCandidatoPorIdAsync(Guid candidatoId, CancellationToken ct = default) => Task.FromResult(candidatoId == Candidato.Id ? Candidato : null);
        public Task<Postulacion> ObtenerOCrearPostulacionAsync(Guid puestoId, Guid candidatoId, Guid reclutadorUsuarioId, DateTime fechaAlta, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Postulacion>> ListarPostulacionesDeCandidatoAsync(Guid candidatoId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<bool> TieneConsentimientoVigenteAsync(Guid candidatoId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task RegistrarConsentimientoAsync(ConsentimientoInformado consentimiento, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Evaluacion>> ListarEvaluacionesCompletasAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task AgregarEvaluacionAsync(Evaluacion evaluacion, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
