using TestRH.Application.Auditoria;
using TestRH.Application.IA;
using TestRH.Application.Psicometria;
using TestRH.Domain;

namespace TestRH.Application.Tests;

// Datos ficticios.
public class ServicioAnalisisIATests
{
    private static readonly Guid EvaluacionId = Guid.Parse("00000000-0000-0000-0000-0000000000e1");
    private static readonly Guid PostulacionId = Guid.Parse("00000000-0000-0000-0000-0000000000a1");
    private static readonly Guid ReclutadorId = Guid.Parse("00000000-0000-0000-0000-0000000000c1");
    private static readonly Guid CandidatoId = Guid.Parse("00000000-0000-0000-0000-0000000000d1");
    private static readonly Guid CandidatoUsuarioId = Guid.Parse("00000000-0000-0000-0000-0000000000d2");
    private static readonly DateTime Ahora = new(2026, 11, 2, 14, 0, 0, DateTimeKind.Utc);

    private const string RespuestaValida = """
        {
          "resumen": "Perfil FICTICIO con organización consolidada.",
          "dimensiones": [{ "codigo": "D1", "nombre": "Organización", "descripcion": "Percentil 70." }],
          "coincidencias": ["Organización dentro del rango."],
          "brechas": [],
          "aspectosAProfundizar": ["Cómo prioriza tareas."],
          "guiaEntrevista": ["Contame una situación con dos entregas el mismo día."]
        }
        """;

    private const string RespuestaConVeredicto = """
        {
          "resumen": "Perfil FICTICIO apto para el rol.",
          "dimensiones": [], "coincidencias": [], "brechas": [], "aspectosAProfundizar": [], "guiaEntrevista": []
        }
        """;

    private const string ReporteValido = """
        {
          "fortalezas": ["Tendés a planificar tus entregas con anticipación."],
          "estiloDeTrabajo": "Solés organizarte por prioridades y sostener rutinas claras.",
          "rolesAfines": ["Coordinación de tareas con plazos"]
        }
        """;

    private const string ReporteQueNombraElPuesto = """
        { "fortalezas": ["Tu perfil encaja con el puesto."], "estiloDeTrabajo": "Solés organizarte.", "rolesAfines": [] }
        """;

    private readonly List<string> pasos = [];
    private readonly EvaluacionesFalsas evaluaciones;
    private readonly PostulacionesFalsas postulaciones;
    private readonly PerfilesFalsos perfiles;
    private readonly ClienteEspia proveedor;
    private readonly InformesEnMemoria informes;
    private readonly ReportesEnMemoria reportes = new();
    private readonly Dictionary<Guid, Guid> candidatos = new() { [CandidatoUsuarioId] = CandidatoId };
    private readonly RegistroFalso registro;
    private readonly AuditoriaEspia auditoria = new();
    private ServicioAnalisisIA servicio;

    public ServicioAnalisisIATests()
    {
        evaluaciones = new(pasos) { [EvaluacionId] = PostulacionId };
        postulaciones = new(pasos) { [PostulacionId] = new(PostulacionId, Guid.NewGuid(), null, CandidatoId, ReclutadorId, "EnEvaluacion") };
        perfiles = new(pasos) { [EvaluacionId] = Perfil() };
        proveedor = new(pasos) { Texto = RespuestaValida };
        informes = new(pasos);
        registro = new(pasos);
        servicio = Servicio();
    }

    private ServicioAnalisisIA Servicio(int maxRegeneraciones = 1, TimeProvider? reloj = null, OpcionesGuardarrailIA? guardarrail = null) => new(
        evaluaciones, postulaciones, new CandidatosFalsos(candidatos), perfiles,
        new ClienteIAAnonimizador(proveedor, new AuditoriaEspia()),
        informes, reportes, registro, auditoria, new GuardarrailContenidoIA(guardarrail ?? new()),
        reloj ?? new RelojFijo(Ahora), maxRegeneraciones);

    private static PerfilCalculadoIA Perfil(bool corregida = true, string descriptor = "Consolidado") =>
        new(corregida, [new DimensionAnonimaIA("D1", "Organización", 4, 70, descriptor, 3, 5, "Coincide")], []);

    private Task<ResultadoInformeIA> GenerarComoReclutador() =>
        servicio.GenerarInformeAsync(EvaluacionId, ReclutadorId, Roles.Reclutador);

    [Fact]
    public async Task Generar_ejecuta_los_pasos_en_orden_y_devuelve_el_informe_generado()
    {
        var resultado = await GenerarComoReclutador();

        Assert.Equal(["C-10", "C-2", "C-6", "proveedor", "registrar", "guardar"], pasos);
        Assert.Equal(ResultadoPedidoIA.Ok, resultado.Resultado);
        var informe = resultado.Informe!;
        Assert.Equal((EstadosInformeIA.Generado, "modelo-ficticio", Ahora), (informe.Estado, informe.ModeloVersion, informe.FechaGeneracion));
        Assert.Equal("Perfil FICTICIO con organización consolidada.", informe.Contenido!.Resumen);
        Assert.Equal(["Contame una situación con dos entregas el mismo día."], informe.GuiaEntrevista);
        var solicitud = Assert.Single(registro.Solicitudes);
        Assert.Equal((EvaluacionId, ResultadosSolicitudIA.Exitosa, "modelo-ficticio"), (solicitud.EvaluacionId, solicitud.Resultado, solicitud.ModeloVersion));
    }

    [Fact]
    public async Task Al_proveedor_solo_llega_el_perfil_del_contrato_C6()
    {
        await GenerarComoReclutador();

        var enviada = Assert.Single(proveedor.Recibidas);
        Assert.Equal(TipoSalidaIA.InformePerfil, enviada.Tipo);
        Assert.Equal(perfiles[EvaluacionId].Dimensiones, enviada.Dimensiones);
    }

    [Fact]
    public async Task Un_reclutador_que_no_es_el_de_la_postulacion_recibe_no_encontrada_sin_llamar_al_proveedor()
    {
        var resultado = await servicio.GenerarInformeAsync(EvaluacionId, Guid.NewGuid(), Roles.Reclutador);

        Assert.Equal(ResultadoPedidoIA.NoEncontrada, resultado.Resultado);
        Assert.Empty(proveedor.Recibidas);
    }

    [Theory]
    [InlineData(Roles.Candidato)]
    [InlineData(Roles.Empresa)] // sin empresas en Gestión todavía no se puede verificar (C-1, GES-03)
    public async Task Roles_sin_acceso_verificable_reciben_no_encontrada(string rol)
    {
        var resultado = await servicio.GenerarInformeAsync(EvaluacionId, ReclutadorId, rol);

        Assert.Equal(ResultadoPedidoIA.NoEncontrada, resultado.Resultado);
        Assert.Empty(proveedor.Recibidas);
    }

    [Fact]
    public async Task El_administrador_genera_sin_ser_el_reclutador_de_la_postulacion()
    {
        var resultado = await servicio.GenerarInformeAsync(EvaluacionId, Guid.NewGuid(), Roles.Administrador);

        Assert.Equal(ResultadoPedidoIA.Ok, resultado.Resultado);
    }

    [Fact]
    public async Task Una_evaluacion_inexistente_devuelve_no_encontrada()
    {
        var resultado = await servicio.GenerarInformeAsync(Guid.NewGuid(), Guid.NewGuid(), Roles.Administrador);

        Assert.Equal(ResultadoPedidoIA.NoEncontrada, resultado.Resultado);
    }

    [Fact]
    public async Task Una_evaluacion_sin_corregir_devuelve_no_corregida_sin_llamar_al_proveedor()
    {
        perfiles[EvaluacionId] = Perfil(corregida: false);

        var resultado = await GenerarComoReclutador();

        Assert.Equal(ResultadoPedidoIA.NoCorregida, resultado.Resultado);
        Assert.Empty(proveedor.Recibidas);
    }

    [Theory]
    [InlineData(ResultadosSolicitudIA.Timeout)]
    [InlineData(ResultadosSolicitudIA.Error)]
    [InlineData(ResultadosSolicitudIA.ProveedorNoDisponible)]
    public async Task Un_fallo_del_proveedor_no_lanza_y_deja_el_informe_no_disponible(string fallo)
    {
        proveedor.Fallo = fallo;

        var resultado = await GenerarComoReclutador();

        Assert.Equal(ResultadoPedidoIA.NoDisponible, resultado.Resultado);
        Assert.Equal(EstadosInformeIA.NoDisponible, resultado.Informe!.Estado);
        Assert.Null(resultado.Informe.Contenido);
        Assert.Equal(fallo, Assert.Single(registro.Solicitudes).Resultado);
        Assert.Null(await informes.ObtenerAsync(EvaluacionId));
    }

    [Fact]
    public async Task Un_perfil_con_un_dato_personal_lo_bloquea_el_decorador_y_el_proveedor_nunca_lo_recibe()
    {
        perfiles[EvaluacionId] = Perfil(descriptor: "ficticia@example.com");

        var resultado = await GenerarComoReclutador();

        Assert.Equal(ResultadoPedidoIA.NoDisponible, resultado.Resultado);
        Assert.Empty(proveedor.Recibidas);
        Assert.Equal(ResultadosSolicitudIA.BloqueadaAnonimizacion, Assert.Single(registro.Solicitudes).Resultado);
    }

    [Theory]
    [InlineData("esto no es JSON")]
    [InlineData("""{ "resumen": "" }""")]
    public async Task Una_respuesta_que_no_respeta_el_formato_se_registra_como_error(string texto)
    {
        proveedor.Texto = texto;

        var resultado = await GenerarComoReclutador();

        Assert.Equal(ResultadoPedidoIA.NoDisponible, resultado.Resultado);
        Assert.Equal(ResultadosSolicitudIA.Error, Assert.Single(registro.Solicitudes).Resultado);
    }

    [Fact]
    public async Task Obtener_antes_de_generar_devuelve_pendiente_y_despues_el_informe_guardado()
    {
        var antes = await servicio.ObtenerInformeAsync(EvaluacionId, ReclutadorId, Roles.Reclutador);
        await GenerarComoReclutador();
        var despues = await servicio.ObtenerInformeAsync(EvaluacionId, ReclutadorId, Roles.Reclutador);

        Assert.Equal((ResultadoPedidoIA.Ok, EstadosInformeIA.Pendiente), (antes.Resultado, antes.Informe!.Estado));
        Assert.Null(antes.Informe.Contenido);
        Assert.Equal((ResultadoPedidoIA.Ok, EstadosInformeIA.Generado), (despues.Resultado, despues.Informe!.Estado));
        Assert.Equal("Perfil FICTICIO con organización consolidada.", despues.Informe.Contenido!.Resumen);
    }

    [Fact]
    public async Task Obtener_de_otro_reclutador_o_de_una_evaluacion_inexistente_devuelve_no_encontrada()
    {
        var otro = await servicio.ObtenerInformeAsync(EvaluacionId, Guid.NewGuid(), Roles.Reclutador);
        var inexistente = await servicio.ObtenerInformeAsync(Guid.NewGuid(), Guid.NewGuid(), Roles.Administrador);

        Assert.Equal(ResultadoPedidoIA.NoEncontrada, otro.Resultado);
        Assert.Equal(ResultadoPedidoIA.NoEncontrada, inexistente.Resultado);
    }

    [Fact]
    public async Task Una_respuesta_con_lenguaje_prohibido_se_regenera_una_vez_con_la_instruccion_reforzada()
    {
        proveedor.Siguientes.Enqueue(RespuestaConVeredicto);

        var resultado = await GenerarComoReclutador();

        Assert.Equal(ResultadoPedidoIA.Ok, resultado.Resultado);
        Assert.Equal("Perfil FICTICIO con organización consolidada.", resultado.Informe!.Contenido!.Resumen);
        Assert.Equal(
            [ServicioAnalisisIA.InstruccionesInforme, ServicioAnalisisIA.InstruccionesInforme + ServicioAnalisisIA.RefuerzoGuardarrail],
            proveedor.Recibidas.Select(r => r.Instrucciones));
        Assert.Equal([ResultadosSolicitudIA.RechazadaGuardarrail, ResultadosSolicitudIA.Exitosa], registro.Solicitudes.Select(s => s.Resultado));
        Assert.NotEqual(registro.Solicitudes[0].Id, registro.Solicitudes[1].Id);
    }

    [Fact]
    public async Task La_duracion_de_cada_solicitud_y_del_informe_se_mide_con_el_reloj_inyectado()
    {
        var reloj = new RelojControlable(Ahora);
        proveedor.AlLlamar = () => reloj.Avanzar(TimeSpan.FromMilliseconds(1500));
        proveedor.Siguientes.Enqueue(RespuestaConVeredicto); // un rechazo y una regeneración: dos solicitudes
        servicio = Servicio(reloj: reloj);

        await GenerarComoReclutador();

        Assert.Equal([1500, 1500], registro.Solicitudes.Select(s => s.DuracionMs)); // cada intento, por separado
        Assert.Equal(3000, (await informes.ObtenerAsync(EvaluacionId))!.DuracionMs); // el informe, de punta a punta
    }

    [Fact]
    public async Task Un_fallo_del_proveedor_queda_registrado_con_la_duracion_hasta_el_fallo()
    {
        var reloj = new RelojControlable(Ahora);
        proveedor.AlLlamar = () => reloj.Avanzar(TimeSpan.FromMilliseconds(30000));
        proveedor.Fallo = ResultadosSolicitudIA.Timeout;
        servicio = Servicio(reloj: reloj);

        await GenerarComoReclutador();

        var solicitud = Assert.Single(registro.Solicitudes);
        Assert.Equal((ResultadosSolicitudIA.Timeout, 30000, "sin-respuesta"), (solicitud.Resultado, solicitud.DuracionMs, solicitud.ModeloVersion));
    }

    [Theory]
    [InlineData(RespuestaConVeredicto)]
    [InlineData("""{ "resumen": "Perfil FICTICIO.", "guiaEntrevista":["¿Por qué deberías ser seleccionado o descartado? Se recomienda contratar."] }""")]
    public async Task Si_el_lenguaje_prohibido_persiste_el_texto_no_se_guarda_y_queda_no_disponible(string texto)
    {
        proveedor.Texto = texto;

        var resultado = await GenerarComoReclutador();

        Assert.Equal(ResultadoPedidoIA.NoDisponible, resultado.Resultado);
        Assert.Null(resultado.Informe!.Contenido);
        Assert.Equal(2, proveedor.Recibidas.Count);
        Assert.All(registro.Solicitudes, s => Assert.Equal(ResultadosSolicitudIA.RechazadaGuardarrail, s.Resultado));
        Assert.Null(await informes.ObtenerAsync(EvaluacionId));
    }

    [Fact]
    public async Task Con_cero_regeneraciones_configuradas_el_primer_rechazo_es_definitivo()
    {
        servicio = Servicio(maxRegeneraciones: 0);
        proveedor.Texto = RespuestaConVeredicto;

        var resultado = await GenerarComoReclutador();

        Assert.Equal(ResultadoPedidoIA.NoDisponible, resultado.Resultado);
        Assert.Single(proveedor.Recibidas);
    }

    [Fact]
    public async Task Un_rechazo_posterior_no_borra_el_informe_anterior()
    {
        await GenerarComoReclutador();
        proveedor.Texto = RespuestaConVeredicto;

        var regenerado = await GenerarComoReclutador();
        var consultado = await servicio.ObtenerInformeAsync(EvaluacionId, ReclutadorId, Roles.Reclutador);

        Assert.Equal(ResultadoPedidoIA.NoDisponible, regenerado.Resultado);
        Assert.Equal(EstadosInformeIA.Generado, consultado.Informe!.Estado);
        Assert.Equal("Perfil FICTICIO con organización consolidada.", consultado.Informe.Contenido!.Resumen);
    }

    [Theory]
    [InlineData(ResultadosSolicitudIA.Timeout)]
    [InlineData(ResultadosSolicitudIA.ProveedorNoDisponible)]
    public async Task Obtener_despues_de_un_intento_fallido_sin_informe_previo_devuelve_no_disponible(string fallo)
    {
        proveedor.Fallo = fallo;
        await GenerarComoReclutador();

        var consultado = await servicio.ObtenerInformeAsync(EvaluacionId, ReclutadorId, Roles.Reclutador);

        Assert.Equal((ResultadoPedidoIA.Ok, EstadosInformeIA.NoDisponible), (consultado.Resultado, consultado.Informe!.Estado));
        Assert.Null(consultado.Informe.Contenido);
    }

    [Fact]
    public async Task Obtener_despues_de_un_intento_fallido_con_informe_previo_devuelve_el_anterior()
    {
        await GenerarComoReclutador();
        proveedor.Fallo = ResultadosSolicitudIA.Timeout;
        await GenerarComoReclutador();

        var consultado = await servicio.ObtenerInformeAsync(EvaluacionId, ReclutadorId, Roles.Reclutador);

        Assert.Equal(EstadosInformeIA.Generado, consultado.Informe!.Estado);
    }

    // ---------- Reporte devolutivo (RF-11) ----------

    private Task<ResultadoReporteIA> GenerarReporteComoAdministrador() => servicio.GenerarReporteAsync(EvaluacionId, Roles.Administrador);

    private Task<ReporteCandidatoDto?> ReporteDelCandidato(Guid? usuarioId = null) =>
        servicio.ObtenerReporteCandidatoAsync(EvaluacionId, usuarioId ?? CandidatoUsuarioId, Roles.Candidato);

    [Fact]
    public async Task El_administrador_genera_el_reporte_sin_revisar_y_queda_registrada_la_solicitud_del_reporte()
    {
        proveedor.Texto = ReporteValido;

        var resultado = await GenerarReporteComoAdministrador();

        Assert.Equal(ResultadoPedidoIA.Ok, resultado.Resultado);
        var reporte = resultado.Reporte!;
        Assert.Equal((EstadosInformeIA.Generado, false, Ahora), (reporte.Estado, reporte.RevisadoPorProfesional, reporte.FechaGeneracion));
        Assert.Equal(["Tendés a planificar tus entregas con anticipación."], reporte.Contenido!.Fortalezas);
        var solicitud = Assert.Single(registro.Solicitudes);
        Assert.Equal((TipoSalidaIA.ReporteDevolutivo, ResultadosSolicitudIA.Exitosa), (solicitud.Tipo, solicitud.Resultado));
    }

    [Fact]
    public async Task Al_proveedor_del_reporte_no_llegan_rango_requerido_estado_ni_marcas_de_validez()
    {
        perfiles[EvaluacionId] = Perfil() with { MarcasValidez = [new MarcaValidezIA("Deseabilidad", true)] };
        proveedor.Texto = ReporteValido;

        await GenerarReporteComoAdministrador();

        var enviada = Assert.Single(proveedor.Recibidas);
        Assert.Equal((TipoSalidaIA.ReporteDevolutivo, ServicioAnalisisIA.InstruccionesReporte), (enviada.Tipo, enviada.Instrucciones));
        var dimension = Assert.Single(enviada.Dimensiones);
        Assert.Equal(("D1", 70m, "Consolidado"), (dimension.Codigo, dimension.Percentil, dimension.Descriptor));
        Assert.Equal((null, null, null), (dimension.RequeridoMinimo, dimension.RequeridoMaximo, dimension.Estado));
        Assert.Empty(enviada.MarcasValidez);
    }

    [Theory]
    [InlineData(Roles.Reclutador)]
    [InlineData(Roles.Empresa)]
    [InlineData(Roles.Candidato)]
    public async Task Solo_el_administrador_genera_lee_y_revisa_el_reporte(string rol)
    {
        proveedor.Texto = ReporteValido;

        Assert.Equal(ResultadoPedidoIA.NoEncontrada, (await servicio.GenerarReporteAsync(EvaluacionId, rol)).Resultado);
        Assert.Equal(ResultadoPedidoIA.NoEncontrada, (await servicio.ObtenerReporteAsync(EvaluacionId, rol)).Resultado);
        Assert.Equal(ResultadoPedidoIA.NoEncontrada, await servicio.MarcarReporteRevisadoAsync(EvaluacionId, rol));
        Assert.Empty(proveedor.Recibidas);
    }

    [Fact]
    public async Task Un_reporte_que_nombra_el_puesto_se_regenera_y_si_persiste_no_se_guarda()
    {
        proveedor.Texto = ReporteQueNombraElPuesto;

        var resultado = await GenerarReporteComoAdministrador();

        Assert.Equal(ResultadoPedidoIA.NoDisponible, resultado.Resultado);
        Assert.Equal(2, proveedor.Recibidas.Count);
        Assert.Equal(ServicioAnalisisIA.InstruccionesReporte + ServicioAnalisisIA.RefuerzoGuardarrail, proveedor.Recibidas[1].Instrucciones);
        Assert.All(registro.Solicitudes, s => Assert.Equal(ResultadosSolicitudIA.RechazadaGuardarrail, s.Resultado));
        Assert.Null(await reportes.ObtenerAsync(EvaluacionId));
    }

    [Fact]
    public async Task El_reporte_de_una_evaluacion_sin_corregir_o_inexistente_no_llama_al_proveedor()
    {
        perfiles[EvaluacionId] = Perfil(corregida: false);

        Assert.Equal(ResultadoPedidoIA.NoCorregida, (await GenerarReporteComoAdministrador()).Resultado);
        Assert.Equal(ResultadoPedidoIA.NoEncontrada, (await servicio.GenerarReporteAsync(Guid.NewGuid(), Roles.Administrador)).Resultado);
        Assert.Empty(proveedor.Recibidas);
    }

    [Fact]
    public async Task El_candidato_ve_su_reporte_solo_despues_de_la_revision_profesional()
    {
        proveedor.Texto = ReporteValido;
        await GenerarReporteComoAdministrador();

        var antes = await ReporteDelCandidato();
        var revision = await servicio.MarcarReporteRevisadoAsync(EvaluacionId, Roles.Administrador);
        var despues = await ReporteDelCandidato();

        Assert.Null(antes); // sin revisar: el controlador responde 404
        Assert.Equal(ResultadoPedidoIA.Ok, revision);
        Assert.Equal("Solés organizarte por prioridades y sostener rutinas claras.", despues!.Contenido.EstiloDeTrabajo);
        Assert.Equal((Ahora, ServicioAnalisisIA.AvisoUsoIA), (despues.FechaGeneracion, despues.AvisoIA));
        Assert.Equal(["ReporteDevolutivoRevisado", "ReporteDevolutivoConsultado"], auditoria.Acciones.Select(a => a.Accion));
    }

    [Fact]
    public async Task Un_reporte_regenerado_vuelve_a_quedar_sin_revisar_para_el_candidato()
    {
        proveedor.Texto = ReporteValido;
        await GenerarReporteComoAdministrador();
        await servicio.MarcarReporteRevisadoAsync(EvaluacionId, Roles.Administrador);

        await GenerarReporteComoAdministrador();

        Assert.Null(await ReporteDelCandidato());
        Assert.Null(await servicio.DescargarReporteCandidatoAsync(EvaluacionId, CandidatoUsuarioId, Roles.Candidato));
    }

    [Fact]
    public async Task Sin_reporte_generado_el_candidato_no_ve_nada_aunque_el_proveedor_haya_fallado()
    {
        proveedor.Fallo = ResultadosSolicitudIA.ProveedorNoDisponible;
        await GenerarReporteComoAdministrador();

        var candidato = await ReporteDelCandidato();
        var administrador = await servicio.ObtenerReporteAsync(EvaluacionId, Roles.Administrador);

        Assert.Null(candidato);
        Assert.Equal(EstadosInformeIA.NoDisponible, administrador.Reporte!.Estado);
        Assert.Empty(auditoria.Acciones);
    }

    [Fact]
    public async Task Otro_candidato_otro_rol_o_una_evaluacion_inexistente_no_ven_el_reporte_aunque_este_revisado()
    {
        proveedor.Texto = ReporteValido;
        await GenerarReporteComoAdministrador();
        await servicio.MarcarReporteRevisadoAsync(EvaluacionId, Roles.Administrador);
        var otroUsuario = Guid.NewGuid();
        candidatos[otroUsuario] = Guid.NewGuid(); // candidato B: existe, pero la evaluación es del A

        Assert.Null(await ReporteDelCandidato(otroUsuario));
        Assert.Null(await servicio.DescargarReporteCandidatoAsync(EvaluacionId, otroUsuario, Roles.Candidato));
        Assert.Null(await ReporteDelCandidato(Guid.NewGuid())); // usuario sin candidato
        Assert.Null(await servicio.ObtenerReporteCandidatoAsync(EvaluacionId, CandidatoUsuarioId, Roles.Reclutador));
        Assert.Null(await servicio.ObtenerReporteCandidatoAsync(Guid.NewGuid(), CandidatoUsuarioId, Roles.Candidato));
        Assert.Equal(["ReporteDevolutivoRevisado"], auditoria.Acciones.Select(a => a.Accion)); // nada que auditar como consulta
    }

    [Fact]
    public async Task Cada_consulta_y_descarga_del_candidato_queda_en_auditoria_con_el_id_del_reporte_y_sin_datos_personales()
    {
        proveedor.Texto = ReporteValido;
        await GenerarReporteComoAdministrador();
        await servicio.MarcarReporteRevisadoAsync(EvaluacionId, Roles.Administrador);
        auditoria.Acciones.Clear();

        await ReporteDelCandidato();
        await ReporteDelCandidato();
        await servicio.DescargarReporteCandidatoAsync(EvaluacionId, CandidatoUsuarioId, Roles.Candidato);

        var reporteId = (await reportes.ObtenerAsync(EvaluacionId))!.Id;
        Assert.Equal(
            ["ReporteDevolutivoConsultado", "ReporteDevolutivoConsultado", "ReporteDevolutivoDescargado"],
            auditoria.Acciones.Select(a => a.Accion));
        Assert.All(auditoria.Acciones, a =>
        {
            Assert.Equal(("ReporteDevolutivo", reporteId), (a.Entidad, a.EntidadId));
            Assert.DoesNotContain("@", a.Detalle);
            Assert.DoesNotContain(CandidatoUsuarioId.ToString(), a.Detalle);
            Assert.DoesNotContain(CandidatoId.ToString(), a.Detalle);
        });
    }

    [Fact]
    public async Task La_descarga_trae_el_contenido_revisado_y_el_aviso_de_uso_de_IA()
    {
        proveedor.Texto = ReporteValido;
        await GenerarReporteComoAdministrador();
        await servicio.MarcarReporteRevisadoAsync(EvaluacionId, Roles.Administrador);

        var archivo = await servicio.DescargarReporteCandidatoAsync(EvaluacionId, CandidatoUsuarioId, Roles.Candidato);

        Assert.Equal("reporte-devolutivo-20261102.txt", archivo!.NombreArchivo);
        Assert.Contains("- Tendés a planificar tus entregas con anticipación.", archivo.Contenido);
        Assert.Contains("Solés organizarte por prioridades y sostener rutinas claras.", archivo.Contenido);
        Assert.Contains("- Coordinación de tareas con plazos", archivo.Contenido);
        Assert.Contains(ServicioAnalisisIA.AvisoUsoIA, archivo.Contenido);
    }

    [Fact]
    public void El_tipo_de_entrada_del_reporte_no_tiene_ningun_campo_del_puesto_ni_del_proceso()
    {
        var propiedades = new[] { typeof(EntradaReporteIA), typeof(DimensionReporteIA) }
            .SelectMany(t => t.GetProperties())
            .Select(p => p.Name)
            .ToList();

        Assert.Equal(["Dimensiones", "Codigo", "Nombre", "ValorBruto", "Percentil", "Descriptor"], propiedades);
        string[] prohibidos = ["requerido", "estado", "marca", "validez", "puesto", "empresa", "postulacion", "brecha", "coincid", "contraste"];
        Assert.DoesNotContain(propiedades, p => prohibidos.Any(x => p.Contains(x, StringComparison.OrdinalIgnoreCase)));
    }

    [Fact]
    public async Task Un_reporte_rechazado_por_el_filtro_se_regenera_una_sola_vez_y_si_la_segunda_pasa_se_guarda_sin_revisar()
    {
        proveedor.Siguientes.Enqueue(ReporteQueNombraElPuesto);
        proveedor.Texto = ReporteValido;

        var resultado = await GenerarReporteComoAdministrador();

        Assert.Equal(ResultadoPedidoIA.Ok, resultado.Resultado);
        Assert.Equal(
            [ServicioAnalisisIA.InstruccionesReporte, ServicioAnalisisIA.InstruccionesReporte + ServicioAnalisisIA.RefuerzoGuardarrail],
            proveedor.Recibidas.Select(r => r.Instrucciones));
        Assert.Equal([ResultadosSolicitudIA.RechazadaGuardarrail, ResultadosSolicitudIA.Exitosa], registro.Solicitudes.Select(s => s.Resultado));
        Assert.False((await reportes.ObtenerAsync(EvaluacionId))!.RevisadoPorProfesional);
    }

    [Theory]
    [InlineData("Tu perfil encaja con lo que buscaba la empresa para la vacante.")]
    [InlineData("Avanzás a la siguiente etapa del proceso de selección.")]
    [InlineData("Quedaste descartado frente a otros candidatos.")]
    [InlineData("Sos apta para la búsqueda.")]
    [InlineData("Tu resultado del proceso fue favorable.")]
    public async Task Una_salida_simulada_con_lenguaje_de_proceso_o_veredicto_nunca_se_guarda(string frase)
    {
        proveedor.Texto = $$"""{ "fortalezas": ["{{frase}}"], "estiloDeTrabajo": "Solés organizarte.", "rolesAfines": [] }""";

        var resultado = await GenerarReporteComoAdministrador();

        Assert.Equal(ResultadoPedidoIA.NoDisponible, resultado.Resultado);
        Assert.Equal(2, proveedor.Recibidas.Count); // el original y una sola regeneración
        Assert.Null(await reportes.ObtenerAsync(EvaluacionId));
    }

    [Fact]
    public async Task Un_termino_agregado_por_configuracion_bloquea_el_reporte()
    {
        servicio = Servicio(guardarrail: new() { TerminosProhibidosReporte = ["rutinas claras"] });
        proveedor.Texto = ReporteValido; // "Solés organizarte por prioridades y sostener rutinas claras."

        var resultado = await GenerarReporteComoAdministrador();

        Assert.Equal(ResultadoPedidoIA.NoDisponible, resultado.Resultado);
        Assert.All(registro.Solicitudes, s => Assert.Equal(ResultadosSolicitudIA.RechazadaGuardarrail, s.Resultado));
        Assert.Null(await reportes.ObtenerAsync(EvaluacionId));
    }

    [Fact]
    public async Task Revisar_sin_reporte_generado_devuelve_sin_reporte()
    {
        Assert.Equal(ResultadoPedidoIA.SinReporte, await servicio.MarcarReporteRevisadoAsync(EvaluacionId, Roles.Administrador));
        Assert.Empty(auditoria.Acciones);
    }

    [Fact]
    public async Task Un_fallo_del_reporte_no_cambia_el_estado_del_informe()
    {
        proveedor.Fallo = ResultadosSolicitudIA.Timeout;
        await GenerarReporteComoAdministrador();

        var informe = await servicio.ObtenerInformeAsync(EvaluacionId, ReclutadorId, Roles.Reclutador);

        Assert.Equal(EstadosInformeIA.Pendiente, informe.Informe!.Estado);
    }

    // ---------- Fakes de los contratos ----------

    private sealed class EvaluacionesFalsas(List<string> pasos) : Dictionary<Guid, Guid>, IEstadoEvaluacionLectura
    {
        public Task<IReadOnlyList<EstadoEvaluacionPostulacionDto>> ObtenerPorPostulacionAsync(Guid postulacionId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EstadoEvaluacionPostulacionDto>>([]);

        public Task<Guid?> ObtenerPostulacionDeEvaluacionAsync(Guid evaluacionId, CancellationToken ct = default)
        {
            pasos.Add("C-10");
            return Task.FromResult(TryGetValue(evaluacionId, out var id) ? id : (Guid?)null);
        }
    }

    private sealed class PostulacionesFalsas(List<string> pasos) : Dictionary<Guid, PostulacionLecturaDto>, IPostulacionLectura
    {
        public Task<PostulacionLecturaDto?> ObtenerAsync(Guid postulacionId, CancellationToken ct = default)
        {
            pasos.Add("C-2");
            return Task.FromResult(this.GetValueOrDefault(postulacionId));
        }
    }

    private sealed class PerfilesFalsos(List<string> pasos) : Dictionary<Guid, PerfilCalculadoIA>, IPerfilCalculadoLectura
    {
        public Task<PerfilCalculadoIA?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default)
        {
            pasos.Add("C-6");
            return Task.FromResult(this.GetValueOrDefault(evaluacionId));
        }
    }

    private sealed class ClienteEspia(List<string> pasos) : IClienteIA
    {
        public List<SolicitudAnonimaIA> Recibidas { get; } = [];
        public string Texto { get; set; } = "";
        public Queue<string> Siguientes { get; } = []; // se usan antes que Texto, una por llamada
        public string? Fallo { get; set; }
        public Action? AlLlamar { get; set; } // por ejemplo, avanzar el reloj lo que "tarda" el proveedor

        public Task<RespuestaClienteIA> GenerarAsync(SolicitudAnonimaIA solicitud, CancellationToken ct = default)
        {
            pasos.Add("proveedor");
            Recibidas.Add(solicitud);
            AlLlamar?.Invoke();
            if (Fallo is not null) throw new FalloProveedorIAException(Fallo, "fallo simulado");
            return Task.FromResult(new RespuestaClienteIA(Siguientes.TryDequeue(out var t) ? t : Texto, "modelo-ficticio"));
        }
    }

    private sealed class InformesEnMemoria(List<string> pasos) : IInformeIARepositorio
    {
        private readonly Dictionary<Guid, InformeIAGuardado> guardados = [];

        public Task<InformeIAGuardado?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default) =>
            Task.FromResult(guardados.GetValueOrDefault(evaluacionId));

        public Task GuardarAsync(InformeIAGuardado informe, CancellationToken ct = default)
        {
            pasos.Add("guardar");
            guardados[informe.EvaluacionId] = informe;
            return Task.CompletedTask;
        }
    }

    private sealed class RegistroFalso(List<string> pasos) : IRegistroSolicitudesIA
    {
        public List<SolicitudIARegistro> Solicitudes { get; } = [];

        public Task RegistrarAsync(SolicitudIARegistro solicitud, CancellationToken ct = default)
        {
            pasos.Add("registrar");
            Solicitudes.Add(solicitud);
            return Task.CompletedTask;
        }

        public Task<string?> ObtenerUltimoResultadoAsync(Guid evaluacionId, TipoSalidaIA tipo, CancellationToken ct = default) =>
            Task.FromResult(Solicitudes.LastOrDefault(s => s.EvaluacionId == evaluacionId && s.Tipo == tipo)?.Resultado);
    }

    private sealed class CandidatosFalsos(Dictionary<Guid, Guid> porUsuario) : ICandidatoDelUsuarioLectura
    {
        public Task<Guid?> ObtenerCandidatoIdAsync(Guid usuarioId, CancellationToken ct = default) =>
            Task.FromResult(porUsuario.TryGetValue(usuarioId, out var id) ? id : (Guid?)null);
    }

    private sealed class ReportesEnMemoria : IReporteDevolutivoRepositorio
    {
        private readonly List<ReporteDevolutivoGuardado> guardados = [];

        public Task<ReporteDevolutivoGuardado?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default) =>
            Task.FromResult(guardados.LastOrDefault(g => g.EvaluacionId == evaluacionId));

        public Task GuardarAsync(ReporteDevolutivoGuardado reporte, CancellationToken ct = default)
        {
            guardados.Add(reporte);
            return Task.CompletedTask;
        }

        public Task<Guid?> MarcarRevisadoAsync(Guid evaluacionId, CancellationToken ct = default)
        {
            var i = guardados.FindLastIndex(g => g.EvaluacionId == evaluacionId);
            if (i < 0) return Task.FromResult<Guid?>(null);
            guardados[i] = guardados[i] with { RevisadoPorProfesional = true };
            return Task.FromResult<Guid?>(guardados[i].Id);
        }
    }

    private sealed class AuditoriaEspia : IAuditoriaRegistro
    {
        public List<(string Accion, string Entidad, Guid EntidadId, string Detalle)> Acciones { get; } = [];

        public Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default)
        {
            Acciones.Add((accion, entidad, entidadId, detalle));
            return Task.CompletedTask;
        }
    }

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }

    /// <summary>Cronómetro manual: el tiempo solo pasa con <see cref="Avanzar"/>. Un tick = 1 ms.</summary>
    private sealed class RelojControlable(DateTime ahora) : TimeProvider
    {
        private long milisegundos;
        public void Avanzar(TimeSpan lapso) => milisegundos += (long)lapso.TotalMilliseconds;
        public override DateTimeOffset GetUtcNow() => ahora.AddMilliseconds(milisegundos);
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => milisegundos;
    }
}
