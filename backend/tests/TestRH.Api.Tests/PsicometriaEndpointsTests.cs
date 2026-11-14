using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TestRH.Application.Auth;
using TestRH.Application.Gestion;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

// Datos ficticios.
public class PsicometriaEndpointsTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    private const string Password = "Prueba123";

    private async Task<(HttpClient Cliente, AuthResponse Sesion)> CrearClienteConRolAsync(string rol)
    {
        var c = factory.CreateClient();
        var email = $"{rol.ToLowerInvariant()}-{Guid.NewGuid():N}@example.com";
        var resp = await c.PostAsJsonAsync("/api/auth/registro",
            new RegistroRequest("Ficticia", "Prueba", email, Password, true, rol));
        resp.EnsureSuccessStatusCode();
        var sesion = (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.Token);
        return (c, sesion);
    }

    private static GuardarInstrumentoRequest SolicitudInstrumentoFicticio(string codigo, string nombre = "Cuestionario Ficticio") =>
        new(
            Codigo: codigo,
            Nombre: nombre,
            TipoCorreccion: TiposCorreccion.SumaSimple,
            Activo: true,
            Dimensiones:
            [
                new DimensionEntradaDto("AUTONOMIA", "Autonomía operativa", [
                    new BaremoDto(1m, 2m, 30m, "Inicial"),
                    new BaremoDto(3m, 4m, 80m, "Consolidado"),
                ]),
            ],
            Items:
            [
                new ItemEntradaDto(1, "Planifico mis entregas antes de comenzar el día.", false, [
                    new OpcionEntradaDto(1, "Rara vez", 1m),
                    new OpcionEntradaDto(2, "Frecuentemente", 2m),
                ], [new ClaveEntradaDto("AUTONOMIA", 1m, false)]),
                new ItemEntradaDto(2, "Postergo las tareas complejas hasta último momento.", false, [
                    new OpcionEntradaDto(1, "Rara vez", 1m),
                    new OpcionEntradaDto(2, "Frecuentemente", 2m),
                ], [new ClaveEntradaDto("AUTONOMIA", 1m, true)]),
            ]);

    [Fact]
    public async Task Candidato_no_puede_crear_ni_listar_instrumentos_de_gestion()
    {
        var (candidato, _) = await CrearClienteConRolAsync(Roles.Candidato);

        var getResp = await candidato.GetAsync("/api/instrumentos");
        var postResp = await candidato.PostAsJsonAsync("/api/instrumentos", SolicitudInstrumentoFicticio("BLOQ1"));

        Assert.Equal(HttpStatusCode.Forbidden, getResp.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, postResp.StatusCode);
    }

    [Fact]
    public async Task Reclutador_importa_instrumento_desde_json_C12_y_rechaza_origen_invalido()
    {
        var (reclutador, _) = await CrearClienteConRolAsync(Roles.Reclutador);
        var codigo = $"IMP-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var jsonValido = new ImportarInstrumentoRequest(
            Origen: "FICTICIO",
            Instrumento: new InstrumentoCabeceraJsonDto(codigo, "Instrumento Importado Ficticio", TiposCorreccion.SumaSimple),
            Dimensiones: [new DimensionJsonDto("D1", "Dimensión Ficticia")],
            Items:
            [
                new ItemJsonDto(1, "Enunciado ficticio 1", false, [
                    new OpcionJsonDto(1, "Opción A", 1m),
                    new OpcionJsonDto(2, "Opción B", 2m),
                ]),
            ],
            Claves: [new ClaveJsonDto(1, "D1", 1m, false)],
            Baremos: [new BaremoJsonDto("D1", 1m, 2m, 50m, "Medio")]);

        var okResp = await reclutador.PostAsJsonAsync("/api/instrumentos/importar", jsonValido);
        Assert.Equal(HttpStatusCode.Created, okResp.StatusCode);
        var creado = await okResp.Content.ReadFromJsonAsync<InstrumentoDetalleDto>();
        Assert.Equal(codigo, creado!.Codigo);
        Assert.Equal(1, creado.Version);

        var jsonSinOrigen = jsonValido with { Origen = "DESCONOCIDO" };
        var badResp = await reclutador.PostAsJsonAsync("/api/instrumentos/importar", jsonSinOrigen);
        Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);
    }

    [Fact]
    public async Task Editar_un_instrumento_usado_en_evaluacion_crea_nueva_version_y_preserva_la_anterior()
    {
        var (reclutador, _) = await CrearClienteConRolAsync(Roles.Reclutador);
        var (_, sesionCandidato) = await CrearClienteConRolAsync(Roles.Candidato);
        var candidatoId = sesionCandidato.Usuario.CandidatoId!.Value;

        var codigo = $"VER-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var rCrear = await reclutador.PostAsJsonAsync("/api/instrumentos", SolicitudInstrumentoFicticio(codigo, "Versión 1 Original"));
        var v1 = (await rCrear.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;
        Assert.Equal(1, v1.Version);

        // Asignar el instrumento a una evaluación lo vuelve inmutable (ADR 0002).
        var rAsig = await reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(candidatoId, InstrumentoId: v1.Id));
        Assert.Equal(HttpStatusCode.Created, rAsig.StatusCode);

        // Editar v1 debe crear automáticamente v2 y mantener v1 intacta.
        var rEdit = await reclutador.PutAsJsonAsync($"/api/instrumentos/{v1.Id}",
            SolicitudInstrumentoFicticio(codigo, "Versión 2 Actualizada"));
        Assert.Equal(HttpStatusCode.OK, rEdit.StatusCode);
        var v2 = (await rEdit.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;

        Assert.NotEqual(v1.Id, v2.Id);
        Assert.Equal(2, v2.Version);
        Assert.Equal("Versión 2 Actualizada", v2.Nombre);

        var v1Intacta = await reclutador.GetFromJsonAsync<InstrumentoDetalleDto>($"/api/instrumentos/{v1.Id}");
        Assert.Equal(1, v1Intacta!.Version);
        Assert.Equal("Versión 1 Original", v1Intacta.Nombre);
        Assert.True(v1Intacta.UsadoEnEvaluaciones);
    }

    [Fact]
    public async Task Flujo_completo_asignacion_consentimiento_retoma_envio_idempotente_y_aislamiento_entre_candidatos()
    {
        var (reclutador, _) = await CrearClienteConRolAsync(Roles.Reclutador);
        var (candidatoA, sesionA) = await CrearClienteConRolAsync(Roles.Candidato);
        var (candidatoB, _) = await CrearClienteConRolAsync(Roles.Candidato);

        var idCandidatoA = sesionA.Usuario.CandidatoId!.Value;

        var codigo = $"EVA-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var rInst = await reclutador.PostAsJsonAsync("/api/instrumentos", SolicitudInstrumentoFicticio(codigo));
        var inst = (await rInst.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;

        // 1. El reclutador asigna el cuestionario al Candidato A.
        var rAsignar = await reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(idCandidatoA, InstrumentoId: inst.Id));
        Assert.Equal(HttpStatusCode.Created, rAsignar.StatusCode);
        var asignada = (await rAsignar.Content.ReadFromJsonAsync<EvaluacionResumenReclutadorDto>())!;
        Assert.Equal(EstadosEvaluacion.Asignada, asignada.Estado);

        // 2. El Candidato B pide la evaluación del Candidato A -> recibe 404 Not Found.
        var rIntruso = await candidatoB.GetAsync($"/api/mis-evaluaciones/{asignada.Id}");
        Assert.Equal(HttpStatusCode.NotFound, rIntruso.StatusCode);

        // 3. El Candidato A intenta iniciar sin aceptar consentimiento -> 400 Bad Request.
        var rSinCons = await candidatoA.PostAsJsonAsync($"/api/mis-evaluaciones/{asignada.Id}/iniciar",
            new IniciarEvaluacionRequest(AceptaTratamientoDatos: false, AceptaUsoIA: true));
        Assert.Equal(HttpStatusCode.BadRequest, rSinCons.StatusCode);

        // 4. El Candidato A acepta consentimiento e inicia -> pasa a EnCurso.
        var rIniciar = await candidatoA.PostAsJsonAsync($"/api/mis-evaluaciones/{asignada.Id}/iniciar",
            new IniciarEvaluacionRequest(AceptaTratamientoDatos: true, AceptaUsoIA: true));
        Assert.Equal(HttpStatusCode.OK, rIniciar.StatusCode);
        var paraRendir = (await rIniciar.Content.ReadFromJsonAsync<EvaluacionParaRendirDto>())!;
        Assert.Equal(EstadosEvaluacion.EnCurso, paraRendir.Estado);
        Assert.Equal(2, paraRendir.Items.Count);

        // 5. Responde el ítem 1 y retoma: la consulta devuelve 1 respuesta guardada y el ítem 2 como siguiente.
        var item1 = paraRendir.Items[0];
        var item2 = paraRendir.Items[1];
        var rResp1 = await candidatoA.PutAsJsonAsync($"/api/mis-evaluaciones/{asignada.Id}/respuestas",
            new GuardarRespuestaRequest(item1.Id, item1.Opciones[1].Id, LatenciaMs: 1450));
        Assert.Equal(HttpStatusCode.OK, rResp1.StatusCode);

        var retoma = await candidatoA.GetFromJsonAsync<EvaluacionParaRendirDto>($"/api/mis-evaluaciones/{asignada.Id}");
        Assert.Single(retoma!.Respuestas);
        Assert.Equal(item2.Id, retoma.SiguienteItemId);

        // 6. Enviar con ítems incompletos se rechaza y mantiene EnCurso.
        var rEnvioIncompleto = await candidatoA.PostAsync($"/api/mis-evaluaciones/{asignada.Id}/enviar", null);
        Assert.Equal(HttpStatusCode.BadRequest, rEnvioIncompleto.StatusCode);

        // 7. Responde el ítem 2 (invertido: elige la opción 1 de valor 1 -> aporta 2) y envía.
        var rResp2 = await candidatoA.PutAsJsonAsync($"/api/mis-evaluaciones/{asignada.Id}/respuestas",
            new GuardarRespuestaRequest(item2.Id, item2.Opciones[0].Id, LatenciaMs: 1800));
        Assert.Equal(HttpStatusCode.OK, rResp2.StatusCode);

        var rEnviar = await candidatoA.PostAsync($"/api/mis-evaluaciones/{asignada.Id}/enviar", null);
        Assert.Equal(HttpStatusCode.OK, rEnviar.StatusCode);
        var resumenCandidato = (await rEnviar.Content.ReadFromJsonAsync<EvaluacionCandidatoResumenDto>())!;
        Assert.Equal(EstadosEvaluacion.Corregida, resumenCandidato.Estado);

        // 8. Doble envío es idempotente y no duplica puntajes.
        var rReenvio = await candidatoA.PostAsync($"/api/mis-evaluaciones/{asignada.Id}/enviar", null);
        Assert.Equal(HttpStatusCode.OK, rReenvio.StatusCode);

        // 9. El reclutador consulta las evaluaciones y ve el puntaje calculado (2 + 2 = 4 -> percentil 80 "Consolidado").
        var listaReclutador = await reclutador.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        var corregida = listaReclutador!.Single(e => e.Id == asignada.Id);
        Assert.Equal(EstadosEvaluacion.Corregida, corregida.Estado);
        Assert.Equal(4m, corregida.PuntajeTotal);
        var dim = Assert.Single(corregida.PuntajesDimension);
        Assert.Equal("AUTONOMIA", dim.DimensionCodigo);
        Assert.Equal(4m, dim.ValorBruto);
        Assert.Equal(80m, dim.Percentil);
        Assert.Equal("Consolidado", dim.Descriptor);
    }

    [Fact]
    public async Task Candidato_puede_desbloquear_cuestionario_con_el_codigo_del_instrumento_sin_duplicar_pendientes()
    {
        var (reclutador, _) = await CrearClienteConRolAsync(Roles.Reclutador);
        var (candidato, _) = await CrearClienteConRolAsync(Roles.Candidato);

        var rCrear = await reclutador.PostAsJsonAsync("/api/instrumentos", SolicitudInstrumentoFicticio("COD-DESBLOQ"));
        Assert.Equal(HttpStatusCode.Created, rCrear.StatusCode);

        // Código inexistente devuelve 400
        var rInvalido = await candidato.PostAsJsonAsync("/api/mis-evaluaciones/desbloquear",
            new DesbloquearEvaluacionRequest("NO-EXISTE"));
        Assert.Equal(HttpStatusCode.BadRequest, rInvalido.StatusCode);

        // Código válido del cuestionario crea y desbloquea la evaluación para la candidata
        var rDesbloqueo1 = await candidato.PostAsJsonAsync("/api/mis-evaluaciones/desbloquear",
            new DesbloquearEvaluacionRequest("  cod-desbloq "));
        Assert.Equal(HttpStatusCode.Created, rDesbloqueo1.StatusCode);
        var ev1 = (await rDesbloqueo1.Content.ReadFromJsonAsync<EvaluacionCandidatoResumenDto>())!;
        Assert.Equal(EstadosEvaluacion.Asignada, ev1.Estado);
        Assert.Equal(2, ev1.TotalItems);

        // Si vuelve a ingresar el mismo código mientras sigue pendiente, reutiliza la evaluación sin duplicarla
        var rDesbloqueo2 = await candidato.PostAsJsonAsync("/api/mis-evaluaciones/desbloquear",
            new DesbloquearEvaluacionRequest("COD-DESBLOQ"));
        Assert.Equal(HttpStatusCode.Created, rDesbloqueo2.StatusCode);
        var ev2 = (await rDesbloqueo2.Content.ReadFromJsonAsync<EvaluacionCandidatoResumenDto>())!;
        Assert.Equal(ev1.Id, ev2.Id);

        // EVA-04: el código de un cuestionario suelto deja la evaluación en el puesto general, sin empresa.
        // Ningún reclutador la ve (ni el que creó el cuestionario); solo el Administrador.
        var listaReclutador = await reclutador.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        Assert.DoesNotContain(listaReclutador!, e => e.Id == ev1.Id);

        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var listaAdmin = await admin.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        Assert.Contains(listaAdmin!, e => e.Id == ev1.Id);
    }

    [Fact]
    public async Task Reclutador_puede_listar_e_instalar_tests_predeterminados_por_puesto_con_opciones_situacionales_ABC()
    {
        var (reclutador, _) = await CrearClienteConRolAsync(Roles.Reclutador);

        var predeterminados = await reclutador.GetFromJsonAsync<List<PlantillaPredeterminadaDto>>("/api/instrumentos/predeterminados");
        Assert.NotNull(predeterminados);
        Assert.Contains(predeterminados!, p => p.Codigo == "IPV-VENTAS");
        Assert.Contains(predeterminados!, p => p.Codigo == "LID-EQUIPOS");

        var rInstalar = await reclutador.PostAsync("/api/instrumentos/predeterminados/IPV-VENTAS", null);
        Assert.Equal(HttpStatusCode.Created, rInstalar.StatusCode);
        var instalado = (await rInstalar.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;
        Assert.Equal("IPV-VENTAS", instalado.Codigo);
        Assert.Equal(1, instalado.Version);
        Assert.Equal(4, instalado.Dimensiones.Count);
        Assert.Equal(8, instalado.Items.Count);
        Assert.All(instalado.Items, i => Assert.Equal(3, i.Opciones.Count));

        // Volver a instalarlo es idempotente y no crea una versión 2 innecesaria
        var rReinstalar = await reclutador.PostAsync("/api/instrumentos/predeterminados/IPV-VENTAS", null);
        Assert.Equal(HttpStatusCode.Created, rReinstalar.StatusCode);
        var reinstalado = (await rReinstalar.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;
        Assert.Equal(instalado.Id, reinstalado.Id);
        Assert.Equal(1, reinstalado.Version);
    }

    [Fact]
    public async Task Autodesbloqueo_sin_puesto_de_empresa_solo_lo_ve_el_administrador_aunque_reutilice_una_postulacion_previa()
    {
        var (recA, _) = await CrearClienteConRolAsync(Roles.Reclutador);
        var (recB, _) = await CrearClienteConRolAsync(Roles.Reclutador);
        var (cand, sesionCand) = await CrearClienteConRolAsync(Roles.Candidato);

        var rInst2 = await recA.PostAsJsonAsync("/api/instrumentos", SolicitudInstrumentoFicticio("AUTODESB-2"));
        Assert.Equal(HttpStatusCode.Created, rInst2.StatusCode);

        // 1. Reclutador A asigna un test: crea la postulación general asociada a Reclutador A.
        var asignada = await EscenarioEvaluaciones.AsignarAsync(recA, sesionCand.Usuario);

        // Reclutador B NO ve la evaluación asignada por Reclutador A.
        var evalsBAntes = await recB.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        Assert.DoesNotContain(evalsBAntes!, e => e.Id == asignada.Id);

        // 2. El candidato autodesbloquea otro cuestionario por código (reutiliza la postulación general).
        var rDesb = await cand.PostAsJsonAsync("/api/mis-evaluaciones/desbloquear",
            new DesbloquearEvaluacionRequest("AUTODESB-2"));
        Assert.Equal(HttpStatusCode.Created, rDesb.StatusCode);
        var autodesbloqueada = (await rDesb.Content.ReadFromJsonAsync<EvaluacionCandidatoResumenDto>())!;

        // EVA-04: la autodesbloqueada sigue al puesto de la batería (general, sin empresa), no a la postulación reutilizada.
        // Ni B ni A la ven, ni por el listado ni por id; A sigue viendo solo la que asignó.
        var evalsBDespues = await recB.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        Assert.DoesNotContain(evalsBDespues!, e => e.Id == autodesbloqueada.Id);
        Assert.DoesNotContain(evalsBDespues!, e => e.Id == asignada.Id);

        var evalsA = await recA.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        Assert.Contains(evalsA!, e => e.Id == asignada.Id);
        Assert.DoesNotContain(evalsA!, e => e.Id == autodesbloqueada.Id);

        Assert.Equal(HttpStatusCode.NotFound, (await recB.GetAsync($"/api/evaluaciones/{autodesbloqueada.Id}/validez")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await recB.GetAsync($"/api/evaluaciones/{autodesbloqueada.Id}/informe")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await recA.GetAsync($"/api/evaluaciones/{autodesbloqueada.Id}/informe")).StatusCode);

        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var evalsAdmin = await admin.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        Assert.Contains(evalsAdmin!, e => e.Id == autodesbloqueada.Id);

        // Tablero (RF-14, Gestión): EVA-04 no cambia su comportamiento.
        var tableroA = await recA.GetFromJsonAsync<PaginadoDto<FilaTableroDto>>("/api/tablero");
        var tableroB = await recB.GetFromJsonAsync<PaginadoDto<FilaTableroDto>>("/api/tablero");
        Assert.Contains(tableroA!.Items, f => f.CandidatoEmail == sesionCand.Usuario.Email);
        Assert.Contains(tableroB!.Items, f => f.CandidatoEmail == sesionCand.Usuario.Email);
    }
}
