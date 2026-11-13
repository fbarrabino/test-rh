using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.Gestion;
using TestRH.Application.IA;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Gestion;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

/// <summary>
/// Pruebas de integración end-to-end entre Gestión y Evaluación (INT-03):
/// flujo completo desde alta organizacional hasta evaluación corregida, tablero y reunión;
/// aislamiento estricto entre dos empresas; y matriz de autorización por rol.
/// </summary>
public sealed class IntegracionGestionEvaluacionTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    private static string CuitUnico()
    {
        var ocho = Random.Shared.Next(10_000_000, 99_999_999).ToString();
        return Empresa.FormatearConDigitoVerificador("30", ocho);
    }

    private async Task<HttpClient> LoginComoAsync(string email, string password)
    {
        var anon = factory.CreateClient();
        var resp = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
        resp.EnsureSuccessStatusCode();
        var auth = (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
        anon.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return anon;
    }

    [Fact]
    public async Task Flujo_completo_gestion_evaluacion_contratos_C2_C3_C4_C5_C8_C10_y_aislamiento_entre_empresas()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);

        // 1. Crear Empresa A y Empresa B con cuentas reales
        var passEmpresa = "EmpresaSegura123";
        var emailEmpA = $"empa-{Guid.NewGuid():N}@example.com";
        var emailEmpB = $"empb-{Guid.NewGuid():N}@example.com";

        var empAResp = await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Integracion Uno S.A.", CuitUnico(), emailEmpA, passEmpresa));
        Assert.Equal(HttpStatusCode.Created, empAResp.StatusCode);
        var empA = (await empAResp.Content.ReadFromJsonAsync<EmpresaDto>())!;

        var empBResp = await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Integracion Dos S.R.L.", CuitUnico(), emailEmpB, passEmpresa));
        Assert.Equal(HttpStatusCode.Created, empBResp.StatusCode);
        var empB = (await empBResp.Content.ReadFromJsonAsync<EmpresaDto>())!;

        using var clienteEmpA = await LoginComoAsync(emailEmpA, passEmpresa);
        using var clienteEmpB = await LoginComoAsync(emailEmpB, passEmpresa);

        // 2. Cada empresa da de alta su propio reclutador (sin pasar empresaId explicito)
        var passRec = "ReclutadorSegura123";
        var emailRecA = $"rec-a-{Guid.NewGuid():N}@example.com";
        var emailRecB = $"rec-b-{Guid.NewGuid():N}@example.com";

        var recAResp = await clienteEmpA.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            null, "Lucia", "Gomez", emailRecA, passRec));
        Assert.Equal(HttpStatusCode.Created, recAResp.StatusCode);

        var recBResp = await clienteEmpB.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            null, "Marcos", "Diaz", emailRecB, passRec));
        Assert.Equal(HttpStatusCode.Created, recBResp.StatusCode);

        using var recA = await LoginComoAsync(emailRecA, passRec);
        using var recB = await LoginComoAsync(emailRecB, passRec);

        // 3. Crear instrumento real en Psicometria (C-8) y Puesto + Perfil Requerido en Empresa A (C-3)
        var codigoInst = $"INT-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var instResp = await recA.PostAsJsonAsync("/api/instrumentos", EscenarioEvaluaciones.InstrumentoFicticio(codigoInst));
        Assert.Equal(HttpStatusCode.Created, instResp.StatusCode);
        var inst = (await instResp.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;

        var puestoAResp = await clienteEmpA.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(
            null, "Analista Funcional Integracion", "Puesto ficticio para E2E"));
        Assert.Equal(HttpStatusCode.Created, puestoAResp.StatusCode);
        var puestoA = (await puestoAResp.Content.ReadFromJsonAsync<PuestoDto>())!;

        var perfilResp = await clienteEmpA.PutAsJsonAsync($"/api/puestos/{puestoA.Id}/perfil", new[]
        {
            new PuestoDimensionDto(codigoInst, "ORDEN", 35m, 80m),
        });
        Assert.Equal(HttpStatusCode.OK, perfilResp.StatusCode);

        // 4. Reclutador A crea candidato + primera postulacion atomica al puesto A
        var emailCandA = $"cand-a-{Guid.NewGuid():N}@example.com";
        var passCandA = "CandidatoSegura123";
        var candAResp = await recA.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
            "Sofia", "Navarro", emailCandA, passCandA, "DNI", "39111222", "1155550000", puestoA.Id));
        Assert.Equal(HttpStatusCode.Created, candAResp.StatusCode);
        var candA = (await candAResp.Content.ReadFromJsonAsync<CandidatoDto>())!;

        var postsA = await recA.GetFromJsonAsync<PaginadoDto<PostulacionDto>>($"/api/postulaciones?puestoId={puestoA.Id}");
        var postA = Assert.Single(postsA!.Items);
        Assert.Equal(candA.Id, postA.CandidatoId);

        // Verificar contrato C-2 y C-3 desde DI real
        using (var scope = factory.Services.CreateScope())
        {
            var lectorPost = scope.ServiceProvider.GetRequiredService<IPostulacionLectura>();
            var contexto = await lectorPost.ObtenerAsync(postA.Id);
            Assert.NotNull(contexto);
            Assert.Equal(empA.Id, contexto!.EmpresaId);
            Assert.Equal(puestoA.Id, contexto.PuestoId);

            var lectorPerfil = scope.ServiceProvider.GetRequiredService<IPerfilRequeridoLectura>();
            var perfilLeido = await lectorPerfil.ObtenerPorPuestoAsync(puestoA.Id);
            Assert.Single(perfilLeido);
            Assert.Equal("ORDEN", perfilLeido[0].DimensionCodigo);
        }

        // 5. Reclutador A crea bateria para puesto A y asigna evaluacion vinculada a postA
        var batResp = await recA.PostAsJsonAsync("/api/baterias", new CrearBateriaRequest(
            $"Bateria {codigoInst}",
            puestoA.Id,
            [new BateriaInstrumentoEntradaDto(inst.Id, 1)]));
        Assert.Equal(HttpStatusCode.Created, batResp.StatusCode);
        var bateriaA = (await batResp.Content.ReadFromJsonAsync<BateriaDto>())!;

        Assert.Equal(Postulacion.EnEvaluacion, postA.Estado);
        var evResp = await recA.PostAsJsonAsync("/api/evaluaciones", new AsignarEvaluacionRequest(
            candA.Id, BateriaId: bateriaA.Id, PostulacionId: postA.Id));
        Assert.Equal(HttpStatusCode.Created, evResp.StatusCode);
        var evAsignada = (await evResp.Content.ReadFromJsonAsync<EvaluacionResumenReclutadorDto>())!;
        Assert.Equal(postA.Id, evAsignada.PostulacionId);

        // 6. Candidato A inicia sesion, registra consentimiento informado (C-4), rinde y envia la evaluacion
        using var clienteCandA = await LoginComoAsync(emailCandA, passCandA);
        var consResp = await clienteCandA.PostAsJsonAsync("/api/consentimiento",
            new RegistrarConsentimientoRequest(true, true));
        Assert.Equal(HttpStatusCode.OK, consResp.StatusCode);

        var iniciarResp = await clienteCandA.PostAsJsonAsync($"/api/mis-evaluaciones/{evAsignada.Id}/iniciar",
            new IniciarEvaluacionRequest(true, true));
        Assert.Equal(HttpStatusCode.OK, iniciarResp.StatusCode);
        var paraRendir = (await iniciarResp.Content.ReadFromJsonAsync<EvaluacionParaRendirDto>())!;

        foreach (var item in paraRendir.Items)
        {
            var putItem = await clienteCandA.PutAsJsonAsync($"/api/mis-evaluaciones/{evAsignada.Id}/respuestas",
                new GuardarRespuestaRequest(item.Id, item.Opciones[^1].Id, 1200));
            Assert.Equal(HttpStatusCode.OK, putItem.StatusCode);
        }

        var enviarResp = await clienteCandA.PostAsync($"/api/mis-evaluaciones/{evAsignada.Id}/enviar", null);
        Assert.Equal(HttpStatusCode.OK, enviarResp.StatusCode);

        var estPostResp = await recA.PatchAsJsonAsync($"/api/postulaciones/{postA.Id}/estado",
            new CambiarEstadoPostulacionRequest(Postulacion.EnEntrevista));
        Assert.Equal(HttpStatusCode.OK, estPostResp.StatusCode);

        // 7. Tablero del reclutador A refleja etapa + evaluacion corregida (C-10),
        // y el reclutador de Gestion (ReclutadorId != UsuarioId) ve la evaluacion, validez e informe IA
        var evalsA = await recA.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        Assert.Contains(evalsA!, e => e.Id == evAsignada.Id && e.Estado == EstadosEvaluacion.Corregida);

        var valRespA = await recA.GetAsync($"/api/evaluaciones/{evAsignada.Id}/validez");
        Assert.Equal(HttpStatusCode.OK, valRespA.StatusCode);

        var tableroA = await recA.GetFromJsonAsync<PaginadoDto<FilaTableroDto>>($"/api/tablero?puestoId={puestoA.Id}");
        var filaTablero = Assert.Single(tableroA!.Items);
        Assert.Equal(postA.Id, filaTablero.PostulacionId);
        Assert.Equal(Postulacion.EnEntrevista, filaTablero.Etapa);
        Assert.Equal(1, filaTablero.EvaluacionesTotal);
        Assert.Equal(1, filaTablero.EvaluacionesCorregidas);

        // 8. Reclutador A agenda entrevista y candidato la ve en sus reuniones
        var reuResp = await recA.PostAsJsonAsync("/api/reuniones", new CrearReunionRequest(
            postA.Id, DateTime.UtcNow.AddDays(3), ModalidadesReunion.Virtual));
        Assert.Equal(HttpStatusCode.Created, reuResp.StatusCode);
        var reunion = (await reuResp.Content.ReadFromJsonAsync<ReunionDto>())!;

        var reuCand = await clienteCandA.GetFromJsonAsync<List<ReunionDto>>("/api/reuniones");
        Assert.Contains(reuCand!, r => r.Id == reunion.Id);

        // 9. Aislamiento entre empresas: Empresa B y Reclutador B NO ven nada de Empresa A
        var evalsB = await recB.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        Assert.DoesNotContain(evalsB!, e => e.Id == evAsignada.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await recB.GetAsync($"/api/evaluaciones/{evAsignada.Id}/validez")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await recB.GetAsync($"/api/evaluaciones/{evAsignada.Id}/informe")).StatusCode);
        var tableroB = await recB.GetFromJsonAsync<PaginadoDto<FilaTableroDto>>("/api/tablero");
        Assert.DoesNotContain(tableroB!.Items, f => f.EmpresaId == empA.Id);

        var postsB = await recB.GetFromJsonAsync<PaginadoDto<PostulacionDto>>("/api/postulaciones");
        Assert.DoesNotContain(postsB!.Items, p => p.EmpresaId == empA.Id);

        Assert.Equal(HttpStatusCode.NotFound, (await clienteEmpB.GetAsync($"/api/puestos/{puestoA.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteEmpB.GetAsync($"/api/puestos/{puestoA.Id}/perfil")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await recB.GetAsync($"/api/postulaciones/{postA.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await recB.GetAsync($"/api/candidatos/{candA.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await recB.GetAsync($"/api/reuniones?postulacionId={postA.Id}")).StatusCode);

        // 10. Auditoria (C-5) registra trazabilidad sin PII
        var auditoria = await admin.GetFromJsonAsync<PaginadoAuditoriaDto>("/api/auditoria?pageSize=50");
        Assert.NotNull(auditoria);
        Assert.Contains(auditoria!.Items, a => a.Entidad == nameof(Postulacion) && a.EntidadId == postA.Id);
        Assert.Contains(auditoria.Items, a => a.Entidad == nameof(Reunion) && a.EntidadId == reunion.Id);
        Assert.DoesNotContain(auditoria.Items, a => a.Detalle.Contains(emailCandA, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Matriz_de_autorizacion_por_rol_protege_todos_los_endpoints_de_gestion()
    {
        using var anon = factory.CreateClient();
        using var candidato = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Candidato);
        using var reclutador = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Reclutador, empresaId: Guid.NewGuid());
        using var empresa = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Empresa, empresaId: Guid.NewGuid());

        // Sin sesion -> 401 Unauthorized
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/empresas")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/tablero")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/auditoria")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/mis-datos/exportar")).StatusCode);

        // Candidato no accede a endpoints organizacionales ni auditoria -> 403 Forbidden
        Assert.Equal(HttpStatusCode.Forbidden, (await candidato.GetAsync("/api/empresas")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await candidato.GetAsync("/api/reclutadores")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await candidato.GetAsync("/api/puestos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await candidato.GetAsync("/api/tablero")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await candidato.GetAsync("/api/auditoria")).StatusCode);

        // Reclutador no gestiona empresas ni auditoria ni resuelve derechos -> 403 Forbidden
        Assert.Equal(HttpStatusCode.Forbidden, (await reclutador.GetAsync("/api/empresas")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reclutador.GetAsync("/api/auditoria")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reclutador.GetAsync("/api/mis-datos/exportar")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await reclutador.PatchAsJsonAsync(
            $"/api/solicitudes-derechos/{Guid.NewGuid()}", new ResolverSolicitudDerechosRequest("Resuelta"))).StatusCode);

        // Empresa no gestiona empresas ni candidatos globales ni auditoria -> 403 Forbidden
        Assert.Equal(HttpStatusCode.Forbidden, (await empresa.GetAsync("/api/empresas")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await empresa.GetAsync("/api/candidatos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await empresa.GetAsync("/api/auditoria")).StatusCode);
    }
}
