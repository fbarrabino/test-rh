using TestRH.Application.Psicometria;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Tests;

// Datos FICTICIOS. Cadena de detectores de validez (EVA-05, RF-07, RNF-06 Chain of Responsibility).
// Definiciones provisorias, a validar con la psicóloga: "superar" es estrictamente mayor que el umbral.
public class DetectoresValidezTests
{
    private static readonly DateTime Ahora = new(2026, 11, 12, 15, 0, 0, DateTimeKind.Utc);

    private static readonly (string Tipo, decimal Valor)[] UmbralesFicticios =
    [
        (TiposUmbralValidez.DeseabilidadSocial, 0.8m),
        (TiposUmbralValidez.LatenciaMinMs, 1000m),
        (TiposUmbralValidez.LatenciaPropMax, 0.2m),
        (TiposUmbralValidez.PatronLongitudMax, 5m),
    ];

    // ---------- Armado de protocolos ficticios ----------

    /// <summary>Un ítem por posición; cada ítem tiene opciones de orden 1 a 4 con valores 1 a 4.</summary>
    private static (Instrumento Instrumento, List<Respuesta> Respuestas) Protocolo(
        int[] opciones,
        int[]? latencias = null,
        int[]? itemsDeseabilidad = null,
        (string Tipo, decimal Valor)[]? umbrales = null,
        string codigo = "VAL-FICT")
    {
        var instrumento = Instrumento.Crear(codigo, "Instrumento Ficticio de Validez", 1, TiposCorreccion.SumaSimple);
        foreach (var (tipo, valor) in umbrales ?? UmbralesFicticios) instrumento.AgregarUmbral(tipo, valor);

        var evaluacionId = Guid.NewGuid();
        var respuestas = new List<Respuesta>();
        for (var i = 0; i < opciones.Length; i++)
        {
            var orden = i + 1;
            var item = instrumento.AgregarItem(orden, $"Enunciado ficticio {orden}", itemsDeseabilidad?.Contains(orden) ?? false);
            for (var o = 1; o <= 4; o++) item.AgregarOpcion(o, $"Opción ficticia {o}", o);
            var latencia = latencias?[i] ?? 2500;
            respuestas.Add(Respuesta.Crear(evaluacionId, item.Id, item.Opciones[opciones[i] - 1].Id, latencia, Ahora));
        }

        return (instrumento, respuestas);
    }

    private static Dictionary<string, ResultadoDeteccion> Ejecutar(
        (Instrumento Instrumento, List<Respuesta> Respuestas) protocolo,
        IEnumerable<IDetectorValidez>? detectores = null)
    {
        var primero = CadenaDetectoresValidez.Enlazar(detectores ?? CadenaDetectoresValidez.PorDefecto());
        var resultados = CadenaDetectoresValidez.Ejecutar(primero, ContextoValidez.Crear(protocolo.Instrumento, protocolo.Respuestas));
        return resultados.ToDictionary(r => r.Detector);
    }

    // Respuestas variadas, sin rachas ni alternancias largas, todas con latencia holgada.
    private static readonly int[] OpcionesNormales = [1, 3, 2, 4, 2, 3, 1, 4, 3, 2];

    // ---------- Cadena ----------

    [Fact]
    public void La_cadena_por_defecto_tiene_cuatro_eslabones_con_codigos_en_mayusculas_y_distintos()
    {
        var detectores = CadenaDetectoresValidez.PorDefecto();

        Assert.Equal(
            [CodigosDetectorValidez.DeseabilidadSocial, CodigosDetectorValidez.Latencia, CodigosDetectorValidez.PatronMecanico, CodigosDetectorValidez.ConsistenciaInterna],
            detectores.Select(d => d.Codigo));
        Assert.All(detectores, d => Assert.Equal(d.Codigo.ToUpperInvariant(), d.Codigo));

        var primero = CadenaDetectoresValidez.Enlazar(detectores);
        Assert.Same(detectores[0], primero);
        Assert.Same(detectores[1], detectores[0].Siguiente);
        Assert.Same(detectores[3], detectores[2].Siguiente);
        Assert.Null(detectores[3].Siguiente);
    }

    [Fact]
    public void Un_protocolo_normal_no_marca_nada()
    {
        var r = Ejecutar(Protocolo(OpcionesNormales, itemsDeseabilidad: [2, 5]));

        Assert.Equal(4, r.Count);
        Assert.All(r.Values, x => Assert.False(x.Marcado));
        Assert.Equal((0.625m, 0.8m), (r[CodigosDetectorValidez.DeseabilidadSocial].Valor, r[CodigosDetectorValidez.DeseabilidadSocial].Umbral));
        Assert.Equal((0m, 0.2m), (r[CodigosDetectorValidez.Latencia].Valor, r[CodigosDetectorValidez.Latencia].Umbral));
        Assert.Equal((3m, 5m), (r[CodigosDetectorValidez.PatronMecanico].Valor, r[CodigosDetectorValidez.PatronMecanico].Umbral));
        Assert.Contains("No supera el umbral", r[CodigosDetectorValidez.PatronMecanico].Detalle);
    }

    [Fact]
    public void El_patron_mecanico_por_racha_de_la_misma_opcion_marca()
    {
        var r = Ejecutar(Protocolo([2, 2, 2, 2, 2, 2, 1, 3, 4, 1]))[CodigosDetectorValidez.PatronMecanico];

        Assert.True(r.Marcado);
        Assert.Equal((6m, 5m), (r.Valor, r.Umbral));
        Assert.Contains("racha de la misma opción (6 ítems)", r.Detalle);
        Assert.Contains("se marca para revisión profesional", r.Detalle);
    }

    [Fact]
    public void El_patron_mecanico_por_alternancia_estricta_marca()
    {
        var r = Ejecutar(Protocolo([1, 4, 1, 4, 1, 4, 1, 4, 2, 3]))[CodigosDetectorValidez.PatronMecanico];

        Assert.True(r.Marcado);
        Assert.Equal(8m, r.Valor);
        Assert.Contains("Racha más larga de la misma opción: 1", r.Detalle);
        Assert.Contains("alternancia entre dos opciones (8 ítems)", r.Detalle);
    }

    [Theory]
    [InlineData(new int[0], 0, 0)]
    [InlineData(new[] { 1 }, 1, 1)]
    [InlineData(new[] { 1, 2 }, 1, 2)]
    [InlineData(new[] { 1, 1, 2, 2 }, 2, 2)]
    [InlineData(new[] { 1, 2, 1, 2, 1 }, 1, 5)]
    [InlineData(new[] { 1, 2, 3, 1, 2, 3 }, 1, 2)]
    [InlineData(new[] { 1, 2, 1, 1, 2, 1, 2 }, 2, 4)]
    [InlineData(new[] { 3, 3, 3, 1, 3, 1 }, 3, 4)]
    public void Racha_y_alternancia_se_calculan_sobre_la_secuencia_de_opciones(int[] secuencia, int racha, int alternancia)
    {
        Assert.Equal(racha, DetectorPatronMecanico.RachaMasLarga(secuencia));
        Assert.Equal(alternancia, DetectorPatronMecanico.AlternanciaMasLarga(secuencia));
    }

    [Fact]
    public void La_latencia_por_debajo_del_minimo_en_mas_items_que_la_proporcion_maxima_marca()
    {
        var r = Ejecutar(Protocolo(OpcionesNormales, latencias: [400, 2500, 350, 2500, 2500, 2500, 300, 2500, 2500, 2500]))[CodigosDetectorValidez.Latencia];

        Assert.True(r.Marcado);
        Assert.Equal((0.3m, 0.2m), (r.Valor, r.Umbral));
        Assert.Contains("3 de 10 ítems respondidos en menos de 1000 ms", r.Detalle);
    }

    [Fact]
    public void La_deseabilidad_social_alta_marca()
    {
        var r = Ejecutar(Protocolo([4, 4, 4, 1, 2, 3, 1, 2, 3, 1], itemsDeseabilidad: [1, 2, 3]))[CodigosDetectorValidez.DeseabilidadSocial];

        Assert.True(r.Marcado);
        Assert.Equal((1m, 0.8m), (r.Valor, r.Umbral));
        Assert.Contains("3 ítems de deseabilidad social", r.Detalle);
    }

    [Fact]
    public void Un_valor_exactamente_igual_al_umbral_no_marca()
    {
        // Deseabilidad: 3/4 y 3/4 = 0,75. Latencia: 2 de 10 por debajo de 1000 ms (1000 exacto no cuenta) = 0,2.
        // Patrón: racha de 5 = umbral 5.
        var umbrales = new[]
        {
            (TiposUmbralValidez.DeseabilidadSocial, 0.75m),
            (TiposUmbralValidez.LatenciaMinMs, 1000m),
            (TiposUmbralValidez.LatenciaPropMax, 0.2m),
            (TiposUmbralValidez.PatronLongitudMax, 5m),
        };
        var r = Ejecutar(Protocolo(
            [3, 3, 1, 1, 1, 1, 1, 2, 4, 3],
            latencias: [999, 500, 1000, 2500, 2500, 2500, 2500, 2500, 2500, 2500],
            itemsDeseabilidad: [1, 2],
            umbrales: umbrales));

        Assert.Equal((0.75m, 0.75m, false), (r[CodigosDetectorValidez.DeseabilidadSocial].Valor, r[CodigosDetectorValidez.DeseabilidadSocial].Umbral, r[CodigosDetectorValidez.DeseabilidadSocial].Marcado));
        Assert.Equal((0.2m, 0.2m, false), (r[CodigosDetectorValidez.Latencia].Valor, r[CodigosDetectorValidez.Latencia].Umbral, r[CodigosDetectorValidez.Latencia].Marcado));
        Assert.Equal((5m, 5m, false), (r[CodigosDetectorValidez.PatronMecanico].Valor, r[CodigosDetectorValidez.PatronMecanico].Umbral, r[CodigosDetectorValidez.PatronMecanico].Marcado));
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(6, false)]
    [InlineData(7, false)]
    public void La_marca_depende_del_umbral_cargado_como_dato_y_no_de_una_constante(int umbral, bool marcado)
    {
        var r = Ejecutar(Protocolo([2, 2, 2, 2, 2, 2, 1, 3, 4, 1], umbrales: [(TiposUmbralValidez.PatronLongitudMax, umbral)]));

        Assert.Equal(marcado, r[CodigosDetectorValidez.PatronMecanico].Marcado);
        Assert.Equal((decimal)umbral, r[CodigosDetectorValidez.PatronMecanico].Umbral);
    }

    [Fact]
    public void Sin_umbrales_ningun_detector_marca_y_el_detalle_lo_informa()
    {
        var r = Ejecutar(Protocolo([4, 4, 4, 4, 4, 4, 4, 4, 4, 4], latencias: Enumerable.Repeat(100, 10).ToArray(), itemsDeseabilidad: [1], umbrales: []));

        Assert.All(r.Values, x => Assert.False(x.Marcado));

        var deseabilidad = r[CodigosDetectorValidez.DeseabilidadSocial];
        Assert.Equal((1m, 0m), (deseabilidad.Valor, deseabilidad.Umbral));
        Assert.EndsWith("Sin umbral DESEABILIDAD_SOCIAL definido para el instrumento: no se marca.", deseabilidad.Detalle);

        var patron = r[CodigosDetectorValidez.PatronMecanico];
        Assert.Equal((10m, 0m), (patron.Valor, patron.Umbral));
        Assert.EndsWith("Sin umbral PATRON_LONGITUD_MAX definido para el instrumento: no se marca.", patron.Detalle);

        var latencia = r[CodigosDetectorValidez.Latencia];
        Assert.StartsWith(DetectorValidezBase.PrefijoNoEvaluable, latencia.Detalle);
        Assert.Contains("LATENCIA_MIN_MS", latencia.Detalle);
        Assert.Contains("LATENCIA_PROP_MAX", latencia.Detalle);
    }

    [Theory]
    [InlineData(TiposUmbralValidez.LatenciaMinMs, TiposUmbralValidez.LatenciaPropMax)]
    [InlineData(TiposUmbralValidez.LatenciaPropMax, TiposUmbralValidez.LatenciaMinMs)]
    public void La_latencia_con_un_solo_umbral_no_es_evaluable(string presente, string faltante)
    {
        var r = Ejecutar(Protocolo(OpcionesNormales, latencias: Enumerable.Repeat(100, 10).ToArray(), umbrales: [(presente, 0.1m)]))[CodigosDetectorValidez.Latencia];

        Assert.False(r.Marcado);
        Assert.Equal((0m, 0m), (r.Valor, r.Umbral));
        Assert.Equal($"{DetectorValidezBase.PrefijoNoEvaluable}Sin umbral {faltante} definido para el instrumento.", r.Detalle);
    }

    [Fact]
    public void Un_instrumento_sin_items_de_deseabilidad_no_es_evaluable_para_ese_detector()
    {
        var r = Ejecutar(Protocolo([4, 4, 4, 3, 2, 1, 4, 4, 4, 4]))[CodigosDetectorValidez.DeseabilidadSocial];

        Assert.False(r.Marcado);
        Assert.Equal((0m, 0m), (r.Valor, r.Umbral));
        Assert.Equal($"{DetectorValidezBase.PrefijoNoEvaluable}el instrumento no tiene ítems de deseabilidad social.", r.Detalle);
    }

    [Fact]
    public void La_deseabilidad_con_un_maximo_de_opcion_no_positivo_no_es_evaluable()
    {
        var instrumento = Instrumento.Crear("VAL-NEG", "Instrumento Ficticio con Valores Negativos", 1, TiposCorreccion.SumaSimple);
        instrumento.AgregarUmbral(TiposUmbralValidez.DeseabilidadSocial, 0.8m);
        var item = instrumento.AgregarItem(1, "Enunciado ficticio", esDeseabilidadSocial: true);
        item.AgregarOpcion(1, "Opción ficticia A", -2m);
        item.AgregarOpcion(2, "Opción ficticia B", 0m);
        var respuestas = new List<Respuesta> { Respuesta.Crear(Guid.NewGuid(), item.Id, item.Opciones[0].Id, 2000, Ahora) };

        var r = Ejecutar((instrumento, respuestas))[CodigosDetectorValidez.DeseabilidadSocial];

        Assert.False(r.Marcado);
        Assert.StartsWith(DetectorValidezBase.PrefijoNoEvaluable, r.Detalle);
        Assert.Contains("valor máximo de opción no positivo", r.Detalle);
    }

    [Fact]
    public void Un_umbral_definido_dos_veces_con_valores_distintos_no_marca()
    {
        var r = Ejecutar(Protocolo([2, 2, 2, 2, 2, 2, 2, 2, 2, 2], umbrales:
        [
            (TiposUmbralValidez.PatronLongitudMax, 3m),
            (TiposUmbralValidez.PatronLongitudMax, 6m),
        ]))[CodigosDetectorValidez.PatronMecanico];

        Assert.False(r.Marcado);
        Assert.Contains("más de un valor para el umbral PATRON_LONGITUD_MAX", r.Detalle);
    }

    [Fact]
    public void La_consistencia_interna_queda_pendiente_de_definicion_profesional_y_nunca_marca()
    {
        var r = Ejecutar(Protocolo([1, 4, 1, 4, 1, 4, 1, 4, 1, 4], latencias: Enumerable.Repeat(10, 10).ToArray(), itemsDeseabilidad: [2, 4]))[CodigosDetectorValidez.ConsistenciaInterna];

        Assert.False(r.Marcado);
        Assert.Equal((0m, 0m), (r.Valor, r.Umbral));
        Assert.Equal($"{DetectorValidezBase.PrefijoNoEvaluable}pendiente de definición profesional (el modelo no tiene pares de ítems ni un índice validado).", r.Detalle);
    }

    [Fact]
    public void Un_detector_que_lanza_no_corta_la_cadena_y_queda_no_evaluable_sin_el_mensaje_del_error()
    {
        var protocolo = Protocolo([2, 2, 2, 2, 2, 2, 1, 3, 4, 1], itemsDeseabilidad: [1]);
        var sinFalla = Ejecutar(protocolo);

        var conFalla = Ejecutar(protocolo,
        [
            new DetectorDeseabilidadSocial(),
            new DetectorQueLanza(),
            new DetectorLatencia(),
            new DetectorPatronMecanico(),
            new DetectorConsistenciaInterna(),
        ]);

        Assert.Equal(5, conFalla.Count);
        var fallido = conFalla[DetectorQueLanza.CodigoPrueba];
        Assert.False(fallido.Marcado);
        Assert.StartsWith(DetectorValidezBase.PrefijoNoEvaluable, fallido.Detalle);
        Assert.Contains(nameof(InvalidOperationException), fallido.Detalle);
        Assert.DoesNotContain("ficticia@example.com", fallido.Detalle);
        Assert.DoesNotContain("Persona Ficticia", fallido.Detalle);
        foreach (var (codigo, esperado) in sinFalla) Assert.Equal(esperado, conFalla[codigo]);
        Assert.True(conFalla[CodigosDetectorValidez.PatronMecanico].Marcado); // los eslabones posteriores corrieron
    }

    [Fact]
    public void Cambiar_el_orden_de_la_cadena_no_cambia_los_resultados()
    {
        var protocolo = Protocolo([4, 4, 4, 4, 4, 4, 1, 4, 1, 4], latencias: [300, 300, 300, 2500, 2500, 2500, 2500, 2500, 2500, 2500], itemsDeseabilidad: [1, 3]);

        var original = Ejecutar(protocolo);
        var invertida = Ejecutar(protocolo, CadenaDetectoresValidez.PorDefecto().Reverse());
        var mezclada = Ejecutar(protocolo,
        [
            new DetectorPatronMecanico(),
            new DetectorConsistenciaInterna(),
            new DetectorDeseabilidadSocial(),
            new DetectorLatencia(),
        ]);

        Assert.Equal(4, original.Count);
        Assert.Contains(original.Values, r => r.Marcado);
        foreach (var (codigo, esperado) in original)
        {
            Assert.Equal(esperado, invertida[codigo]);
            Assert.Equal(esperado, mezclada[codigo]);
        }
    }

    [Fact]
    public void Un_detector_nuevo_se_agrega_como_una_clase_mas_sin_tocar_los_existentes()
    {
        var protocolo = Protocolo(OpcionesNormales, itemsDeseabilidad: [2]);
        var base4 = Ejecutar(protocolo);

        var con5 = Ejecutar(protocolo, [.. CadenaDetectoresValidez.PorDefecto(), new DetectorDePrueba()]);

        Assert.Equal(5, con5.Count);
        Assert.Equal(new ResultadoDeteccion(DetectorDePrueba.CodigoPrueba, 10m, 0m, false, "Respuestas analizadas: 10."), con5[DetectorDePrueba.CodigoPrueba]);
        foreach (var (codigo, esperado) in base4) Assert.Equal(esperado, con5[codigo]);
    }

    [Fact]
    public void Un_codigo_de_detector_repetido_se_rechaza_al_armar_la_cadena()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CadenaDetectoresValidez.Enlazar([new DetectorLatencia(), new DetectorPatronMecanico(), new DetectorLatencia()]));

        Assert.Contains(CodigosDetectorValidez.Latencia, ex.Message);
    }

    [Fact]
    public void Ninguna_salida_dice_que_el_protocolo_fue_invalidado_descartado_o_es_apto()
    {
        var detalles = new[]
            {
                Protocolo(OpcionesNormales, itemsDeseabilidad: [2, 5]),
                Protocolo([4, 4, 4, 4, 4, 4, 4, 4, 4, 4], latencias: Enumerable.Repeat(10, 10).ToArray(), itemsDeseabilidad: [1, 2]),
                Protocolo([1, 4, 1, 4, 1, 4, 1, 4, 1, 4], umbrales: []),
                Protocolo([2, 3, 2, 3], umbrales: [(TiposUmbralValidez.PatronLongitudMax, 1m), (TiposUmbralValidez.PatronLongitudMax, 2m)]),
            }
            .SelectMany(p => Ejecutar(p, [.. CadenaDetectoresValidez.PorDefecto(), new DetectorQueLanza()]).Values)
            .Select(r => r.Detalle.ToLowerInvariant())
            .ToList();

        Assert.Contains(detalles, d => d.Contains("se marca para revisión profesional"));
        // "invalidoperationexception" es el nombre técnico del error del detector de prueba, no un juicio sobre el protocolo.
        foreach (var prohibida in new[] { "inválid", "invalidad", "invalidó", "invalida ", "descart", "apto", "rechaz", "anulad" })
            Assert.DoesNotContain(detalles, d => d.Contains(prohibida));
    }

    // ---------- ServicioValidez (Application) ----------

    [Fact]
    public void El_servicio_ejecuta_la_cadena_por_instrumento_con_los_umbrales_de_cada_uno()
    {
        var conUmbral = Instrumento.Crear("VAL-A", "Instrumento Ficticio A", 1, TiposCorreccion.SumaSimple);
        conUmbral.AgregarUmbral(TiposUmbralValidez.PatronLongitudMax, 1m);
        var sinUmbral = Instrumento.Crear("VAL-B", "Instrumento Ficticio B", 2, TiposCorreccion.SumaSimple);
        var evaluacion = EvaluacionRespondida([conUmbral, sinUmbral]);

        var resultados = new ServicioValidez(CadenaDetectoresValidez.PorDefecto(), new RepositorioValidezFalso())
            .Evaluar(evaluacion, [conUmbral, sinUmbral]);

        Assert.Equal(8, resultados.Count);
        Assert.All(resultados, r => Assert.Equal(evaluacion.Id, r.EvaluacionId));
        Assert.Equal(4, resultados.Count(r => r.Detalle.StartsWith("Instrumento VAL-A v1. ")));
        Assert.Equal(4, resultados.Count(r => r.Detalle.StartsWith("Instrumento VAL-B v2. ")));
        var marcado = Assert.Single(resultados, r => r.Marcado);
        Assert.Equal(CodigosDetectorValidez.PatronMecanico, marcado.Detector);
        Assert.StartsWith("Instrumento VAL-A", marcado.Detalle);
    }

    [Fact]
    public void Si_la_cadena_entera_falla_el_servicio_no_lanza_y_no_devuelve_resultados()
    {
        var instrumento = Instrumento.Crear("VAL-C", "Instrumento Ficticio C", 1, TiposCorreccion.SumaSimple);
        var evaluacion = EvaluacionRespondida([instrumento]);

        var rota = new ServicioValidez([new EslabonQueRompe()], new RepositorioValidezFalso()).Evaluar(evaluacion, [instrumento]);
        var repetida = new ServicioValidez([new DetectorLatencia(), new DetectorLatencia()], new RepositorioValidezFalso()).Evaluar(evaluacion, [instrumento]);

        Assert.Empty(rota);
        Assert.Empty(repetida);
    }

    [Fact]
    public async Task Evaluar_y_registrar_reemplaza_los_resultados_de_la_evaluacion()
    {
        var instrumento = Instrumento.Crear("VAL-D", "Instrumento Ficticio D", 1, TiposCorreccion.SumaSimple);
        var evaluacion = EvaluacionRespondida([instrumento]);
        var repo = new RepositorioValidezFalso();
        var servicio = new ServicioValidez(CadenaDetectoresValidez.PorDefecto(), repo);

        await servicio.EvaluarYRegistrarAsync(evaluacion, [instrumento]);
        await servicio.EvaluarYRegistrarAsync(evaluacion, [instrumento]);

        Assert.Equal(4, (await servicio.ListarAsync(evaluacion.Id)).Count);
        Assert.Empty(await servicio.EvaluacionesConMarcasAsync([]));
    }

    private static Evaluacion EvaluacionRespondida(IReadOnlyList<Instrumento> instrumentos)
    {
        foreach (var inst in instrumentos)
        {
            for (var orden = 1; orden <= 3; orden++)
            {
                var item = inst.AgregarItem(orden, $"Enunciado ficticio {orden}");
                item.AgregarOpcion(1, "Opción ficticia 1", 1m);
                item.AgregarOpcion(2, "Opción ficticia 2", 2m);
            }
        }

        var evaluacion = Evaluacion.Asignar(Guid.NewGuid(), Guid.NewGuid(), instrumentos.Select((i, n) => (i.Id, n + 1)).ToList(), Ahora);
        evaluacion.Iniciar(Ahora);
        foreach (var inst in instrumentos)
            foreach (var item in inst.Items)
                evaluacion.RegistrarRespuesta(item.Id, item.Opciones[item.Orden % 2].Id, 2000, Ahora); // 2, 1, 2: alternancia de 3
        return evaluacion;
    }

    // ---------- Dobles ----------

    private sealed class DetectorQueLanza : DetectorValidezBase
    {
        public const string CodigoPrueba = "LANZA_FICTICIO";
        public override string Codigo => CodigoPrueba;

        protected override ResultadoDeteccion Detectar(ContextoValidez contexto) =>
            throw new InvalidOperationException("Falla ficticia con datos de Persona Ficticia ficticia@example.com");
    }

    /// <summary>Detector agregado solo en el test: una clase más, sin tocar los existentes.</summary>
    private sealed class DetectorDePrueba : DetectorValidezBase
    {
        public const string CodigoPrueba = "PRUEBA_FICTICIA";
        public override string Codigo => CodigoPrueba;

        protected override ResultadoDeteccion Detectar(ContextoValidez contexto) =>
            new(Codigo, contexto.Respuestas.Count, 0m, false, $"Respuestas analizadas: {contexto.Respuestas.Count}.");
    }

    private sealed class EslabonQueRompe : IDetectorValidez
    {
        public string Codigo => "ROMPE_FICTICIO";
        public IDetectorValidez? Siguiente { get; private set; }
        public void EnlazarSiguiente(IDetectorValidez? siguiente) => Siguiente = siguiente;
        public void Procesar(ContextoValidez contexto, ICollection<ResultadoDeteccion> resultados) =>
            throw new InvalidOperationException("Falla ficticia de la cadena.");
    }

    private sealed class RepositorioValidezFalso : IResultadoValidezRepositorio
    {
        private readonly List<ResultadoValidez> guardados = [];

        public Task ReemplazarAsync(Guid evaluacionId, IReadOnlyCollection<ResultadoValidez> resultados, CancellationToken ct = default)
        {
            guardados.RemoveAll(r => r.EvaluacionId == evaluacionId);
            guardados.AddRange(resultados);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ResultadoValidez>> ListarPorEvaluacionAsync(Guid evaluacionId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ResultadoValidez>>(guardados.Where(r => r.EvaluacionId == evaluacionId).ToList());

        public Task<IReadOnlySet<Guid>> EvaluacionesConMarcasAsync(IReadOnlyCollection<Guid> evaluacionIds, CancellationToken ct = default) =>
            throw new InvalidOperationException("Con una lista vacía el servicio no debe consultar el repositorio.");
    }
}
