using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TestRH.Application.Auth;
using TestRH.Application.Gestion;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Gestion;

namespace TestRH.Api.Tests;

/// <summary>
/// Pruebas de integración para autogestión de empresas, invitaciones de reclutadores
/// y supervisión de evaluaciones por el rol Empresa.
/// </summary>
public sealed class InvitacionesEmpresaTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    private static string CuitUnico()
    {
        var ocho = Random.Shared.Next(10_000_000, 99_999_999).ToString();
        return Empresa.FormatearConDigitoVerificador("30", ocho);
    }

    private HttpClient ClienteConToken(string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<(AuthResponse Auth, HttpClient Cliente)> RegistrarEmpresaAsync(string razonSocial, string? cuit = null)
    {
        var anon = factory.CreateClient();
        var email = $"emp-{Guid.NewGuid():N}@example.com";
        var resp = await anon.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Dirección",
            apellido = razonSocial.Split(' ')[0],
            email,
            password = "PasswordSegura1",
            aceptaTerminos = true,
            rol = Roles.Empresa,
            razonSocial,
            cuit = cuit ?? CuitUnico(),
        });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var auth = (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
        return (auth, ClienteConToken(auth.Token));
    }

    [Fact]
    public async Task Registro_publico_como_empresa_crea_organizacion_activa_y_valida_cuit()
    {
        var cuit = CuitUnico();
        var (auth, cliente) = await RegistrarEmpresaAsync("Talento Norte S.A.", cuit);

        Assert.Equal(Roles.Empresa, auth.Usuario.Rol);
        Assert.NotNull(auth.Usuario.EmpresaId);

        // Puede operar de inmediato sobre sus propios puestos e invitaciones
        var puestos = await cliente.GetAsync("/api/puestos");
        Assert.Equal(HttpStatusCode.OK, puestos.StatusCode);

        // CUIT duplicado e inválido son rechazados en el registro público
        var anon = factory.CreateClient();
        var dupResp = await anon.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Otra",
            apellido = "Dirección",
            email = $"emp-dup-{Guid.NewGuid():N}@example.com",
            password = "PasswordSegura1",
            aceptaTerminos = true,
            rol = Roles.Empresa,
            razonSocial = "Empresa Duplicada S.A.",
            cuit,
        });
        Assert.Equal(HttpStatusCode.BadRequest, dupResp.StatusCode);

        var badCuitResp = await anon.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Mala",
            apellido = "Clave",
            email = $"emp-bad-{Guid.NewGuid():N}@example.com",
            password = "PasswordSegura1",
            aceptaTerminos = true,
            rol = Roles.Empresa,
            razonSocial = "CUIT Inválido S.A.",
            cuit = "30-00000000-0",
        });
        Assert.Equal(HttpStatusCode.BadRequest, badCuitResp.StatusCode);
    }

    [Fact]
    public async Task Flujo_invitaciones_por_codigo_en_registro_revocacion_y_aislamiento()
    {
        var (authEmpA, empA) = await RegistrarEmpresaAsync("Alfa Selección S.A.");
        var (_, empB) = await RegistrarEmpresaAsync("Beta Capital S.R.L.");
        using var _a = empA;
        using var _b = empB;

        var emailRec = $"rec-inv-{Guid.NewGuid():N}@example.com";
        var invResp = await empA.PostAsJsonAsync("/api/reclutadores/invitaciones", new
        {
            email = emailRec,
            nombre = "Carla",
            apellido = "Pérez",
        });
        Assert.Equal(HttpStatusCode.Created, invResp.StatusCode);
        var inv = (await invResp.Content.ReadFromJsonAsync<InvitacionReclutadorDto>())!;
        Assert.StartsWith("INV-", inv.Codigo);
        Assert.Equal(EstadosInvitacion.Pendiente, inv.Estado);
        Assert.Equal("Alfa Selección S.A.", inv.EmpresaRazonSocial);

        // No permite duplicar una invitación pendiente para la misma empresa y correo
        var dupInvResp = await empA.PostAsJsonAsync("/api/reclutadores/invitaciones", new
        {
            email = emailRec,
        });
        Assert.Equal(HttpStatusCode.BadRequest, dupInvResp.StatusCode);

        // Empresa B no ve ni puede revocar la invitación de Empresa A
        var listaB = await empB.GetFromJsonAsync<List<InvitacionReclutadorDto>>("/api/reclutadores/invitaciones");
        Assert.DoesNotContain(listaB!, i => i.Id == inv.Id);
        var revAjena = await empB.PatchAsync($"/api/reclutadores/invitaciones/{inv.Id}/revocar", null);
        Assert.Equal(HttpStatusCode.NotFound, revAjena.StatusCode);

        // Correo distinto no puede consumir el código
        var anon = factory.CreateClient();
        var correoErroneo = await anon.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Otro",
            apellido = "Usuario",
            email = $"otro-{Guid.NewGuid():N}@example.com",
            password = "PasswordSegura1",
            aceptaTerminos = true,
            rol = Roles.Reclutador,
            codigoInvitacion = inv.Codigo,
        });
        Assert.Equal(HttpStatusCode.BadRequest, correoErroneo.StatusCode);

        // Registro válido con el correo invitado queda vinculado automáticamente a Empresa A
        var regOk = await anon.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Carla",
            apellido = "Pérez",
            email = emailRec,
            password = "PasswordSegura1",
            aceptaTerminos = true,
            rol = Roles.Reclutador,
            codigoInvitacion = inv.Codigo.ToLowerInvariant(),
        });
        Assert.Equal(HttpStatusCode.Created, regOk.StatusCode);
        var authRec = (await regOk.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.Equal(Roles.Reclutador, authRec.Usuario.Rol);
        Assert.Equal(authEmpA.Usuario.EmpresaId, authRec.Usuario.EmpresaId);
        Assert.NotNull(authRec.Usuario.ReclutadorId);

        // La invitación figura como Aceptada y no puede volver a reutilizarse
        var listaA = await empA.GetFromJsonAsync<List<InvitacionReclutadorDto>>("/api/reclutadores/invitaciones");
        var aceptada = Assert.Single(listaA!, i => i.Id == inv.Id);
        Assert.Equal(EstadosInvitacion.Aceptada, aceptada.Estado);

        // Emitir otra invitación y revocarla impide su uso posterior
        var emailRev = $"rec-rev-{Guid.NewGuid():N}@example.com";
        var inv2Resp = await empA.PostAsJsonAsync("/api/reclutadores/invitaciones", new { email = emailRev });
        Assert.Equal(HttpStatusCode.Created, inv2Resp.StatusCode);
        var inv2 = (await inv2Resp.Content.ReadFromJsonAsync<InvitacionReclutadorDto>())!;

        var revOk = await empA.PatchAsync($"/api/reclutadores/invitaciones/{inv2.Id}/revocar", null);
        Assert.Equal(HttpStatusCode.OK, revOk.StatusCode);
        var revocadaDto = (await revOk.Content.ReadFromJsonAsync<InvitacionReclutadorDto>())!;
        Assert.Equal(EstadosInvitacion.Revocada, revocadaDto.Estado);

        var regRevocada = await anon.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Rev",
            apellido = "Uno",
            email = emailRev,
            password = "PasswordSegura1",
            aceptaTerminos = true,
            rol = Roles.Reclutador,
            codigoInvitacion = inv2.Codigo,
        });
        Assert.Equal(HttpStatusCode.BadRequest, regRevocada.StatusCode);
    }

    [Fact]
    public async Task Reclutador_independiente_puede_rechazar_y_aceptar_invitaciones_con_sesion_renovada()
    {
        var (authEmpA, empA) = await RegistrarEmpresaAsync("Uno Talento S.A.");
        var (_, empB) = await RegistrarEmpresaAsync("Dos Talento S.A.");
        using var _a = empA;
        using var _b = empB;

        // Se registra primero como reclutador independiente (sin empresa ni código)
        var anon = factory.CreateClient();
        var emailIndep = $"indep-{Guid.NewGuid():N}@example.com";
        var regIndep = await anon.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Sofía",
            apellido = "Independiente",
            email = emailIndep,
            password = "PasswordSegura1",
            aceptaTerminos = true,
            rol = Roles.Reclutador,
        });
        Assert.Equal(HttpStatusCode.Created, regIndep.StatusCode);
        var authIndep = (await regIndep.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.Null(authIndep.Usuario.EmpresaId);
        Assert.Null(authIndep.Usuario.ReclutadorId);

        using var clienteIndep = ClienteConToken(authIndep.Token);

        // Ambas empresas invitan al mismo reclutador independiente
        var invAResp = await empA.PostAsJsonAsync("/api/reclutadores/invitaciones", new { email = emailIndep });
        var invBResp = await empB.PostAsJsonAsync("/api/reclutadores/invitaciones", new { email = emailIndep });
        Assert.Equal(HttpStatusCode.Created, invAResp.StatusCode);
        Assert.Equal(HttpStatusCode.Created, invBResp.StatusCode);
        var invA = (await invAResp.Content.ReadFromJsonAsync<InvitacionReclutadorDto>())!;
        var invB = (await invBResp.Content.ReadFromJsonAsync<InvitacionReclutadorDto>())!;

        // usuario-actual y invitaciones/mias exponen ambas invitaciones pendientes
        var actual = await clienteIndep.GetFromJsonAsync<UsuarioDto>("/api/auth/usuario-actual");
        Assert.NotNull(actual!.InvitacionesPendientes);
        Assert.Equal(2, actual.InvitacionesPendientes!.Count);

        var mias = await clienteIndep.GetFromJsonAsync<List<InvitacionUsuarioDto>>("/api/reclutadores/invitaciones/mias");
        Assert.Equal(2, mias!.Count);

        // Rechaza la invitación de Empresa B
        var rechazarResp = await clienteIndep.PostAsync($"/api/reclutadores/invitaciones/{invB.Id}/rechazar", null);
        Assert.Equal(HttpStatusCode.OK, rechazarResp.StatusCode);

        var miasDespuesRechazo = await clienteIndep.GetFromJsonAsync<List<InvitacionUsuarioDto>>("/api/reclutadores/invitaciones/mias");
        var unicaPendiente = Assert.Single(miasDespuesRechazo!);
        Assert.Equal(invA.Id, unicaPendiente.Id);

        // Acepta la invitación de Empresa A y recibe nuevo JWT con EmpresaId y ReclutadorId
        var aceptarResp = await clienteIndep.PostAsJsonAsync("/api/reclutadores/invitaciones/aceptar", new
        {
            codigo = invA.Codigo,
        });
        Assert.Equal(HttpStatusCode.OK, aceptarResp.StatusCode);
        var renovada = (await aceptarResp.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.Equal(authEmpA.Usuario.EmpresaId, renovada.Usuario.EmpresaId);
        Assert.NotNull(renovada.Usuario.ReclutadorId);
        Assert.Empty(renovada.Usuario.InvitacionesPendientes ?? []);

        // Administrador también puede emitir invitaciones especificando empresaId
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var invAdminResp = await admin.PostAsJsonAsync("/api/reclutadores/invitaciones", new
        {
            empresaId = authEmpA.Usuario.EmpresaId,
            email = $"admin-inv-{Guid.NewGuid():N}@example.com",
        });
        Assert.Equal(HttpStatusCode.Created, invAdminResp.StatusCode);
    }

    [Fact]
    public async Task Rol_empresa_supervisa_evaluaciones_instrumentos_y_baterias_sin_ver_otras_empresas_ni_validez()
    {
        var (_, empA) = await RegistrarEmpresaAsync("Supervisora A S.A.");
        var (_, empB) = await RegistrarEmpresaAsync("Ajena B S.A.");
        using var _a = empA;
        using var _b = empB;

        var emailRecA = $"rec-sup-a-{Guid.NewGuid():N}@example.com";
        var invAResp = await empA.PostAsJsonAsync("/api/reclutadores/invitaciones", new { email = emailRecA });
        Assert.Equal(HttpStatusCode.Created, invAResp.StatusCode);
        var invA = (await invAResp.Content.ReadFromJsonAsync<InvitacionReclutadorDto>())!;

        var anon = factory.CreateClient();
        var regRecAResp = await anon.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Rec",
            apellido = "Supervisado",
            email = emailRecA,
            password = "PasswordSegura1",
            aceptaTerminos = true,
            rol = Roles.Reclutador,
            codigoInvitacion = invA.Codigo,
        });
        Assert.Equal(HttpStatusCode.Created, regRecAResp.StatusCode);
        var authRecA = (await regRecAResp.Content.ReadFromJsonAsync<AuthResponse>())!;
        using var recA = ClienteConToken(authRecA.Token);

        // Empresa A crea un puesto y su reclutador crea instrumento, batería, candidato y evaluación
        var puestoResp = await empA.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(
            null, "Analista de Riesgos", "Puesto para prueba de supervisión"));
        Assert.Equal(HttpStatusCode.Created, puestoResp.StatusCode);
        var puesto = (await puestoResp.Content.ReadFromJsonAsync<PuestoDto>())!;

        var codInst = $"SUP-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var instResp = await recA.PostAsJsonAsync("/api/instrumentos", EscenarioEvaluaciones.InstrumentoFicticio(codInst));
        Assert.Equal(HttpStatusCode.Created, instResp.StatusCode);
        var inst = (await instResp.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;

        var batResp = await recA.PostAsJsonAsync("/api/baterias", new CrearBateriaRequest(
            $"Batería {codInst}",
            puesto.Id,
            [new BateriaInstrumentoEntradaDto(inst.Id, 1)]));
        Assert.Equal(HttpStatusCode.Created, batResp.StatusCode);
        var bateria = (await batResp.Content.ReadFromJsonAsync<BateriaDto>())!;

        var emailCand = $"cand-sup-{Guid.NewGuid():N}@example.com";
        var candResp = await recA.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
            "Lucas", "Gómez", emailCand, "PasswordSegura1", "DNI", "40999888", "1144445555", puesto.Id));
        Assert.Equal(HttpStatusCode.Created, candResp.StatusCode);
        var cand = (await candResp.Content.ReadFromJsonAsync<CandidatoDto>())!;

        var posts = await recA.GetFromJsonAsync<PaginadoDto<PostulacionDto>>($"/api/postulaciones?puestoId={puesto.Id}");
        var postulacion = Assert.Single(posts!.Items);

        var evResp = await recA.PostAsJsonAsync("/api/evaluaciones", new AsignarEvaluacionRequest(
            cand.Id, BateriaId: bateria.Id, PostulacionId: postulacion.Id));
        Assert.Equal(HttpStatusCode.Created, evResp.StatusCode);
        var eval = (await evResp.Content.ReadFromJsonAsync<EvaluacionResumenReclutadorDto>())!;

        // Candidato rinde y envía la evaluación para que quede Corregida y genere perfil
        var loginCandResp = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest(emailCand, "PasswordSegura1"));
        Assert.Equal(HttpStatusCode.OK, loginCandResp.StatusCode);
        var authCand = (await loginCandResp.Content.ReadFromJsonAsync<AuthResponse>())!;
        using var clienteCand = ClienteConToken(authCand.Token);
        Assert.Equal(HttpStatusCode.OK, (await clienteCand.PostAsJsonAsync("/api/consentimiento", new RegistrarConsentimientoRequest(true, true))).StatusCode);
        var iniResp = await clienteCand.PostAsJsonAsync($"/api/mis-evaluaciones/{eval.Id}/iniciar", new IniciarEvaluacionRequest(true, true));
        Assert.Equal(HttpStatusCode.OK, iniResp.StatusCode);
        var paraRendir = (await iniResp.Content.ReadFromJsonAsync<EvaluacionParaRendirDto>())!;
        foreach (var item in paraRendir.Items)
        {
            Assert.Equal(HttpStatusCode.OK, (await clienteCand.PutAsJsonAsync($"/api/mis-evaluaciones/{eval.Id}/respuestas",
                new GuardarRespuestaRequest(item.Id, item.Opciones[^1].Id, 1200))).StatusCode);
        }
        Assert.Equal(HttpStatusCode.OK, (await clienteCand.PostAsync($"/api/mis-evaluaciones/{eval.Id}/enviar", null)).StatusCode);

        // Empresa A puede supervisar sus evaluaciones, perfiles, catálogo e instrumentos/baterías en lectura
        var listaA = await empA.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        Assert.Contains(listaA!, e => e.Id == eval.Id);

        var perfilA = await empA.GetAsync($"/api/evaluaciones/{eval.Id}/perfil");
        Assert.Equal(HttpStatusCode.OK, perfilA.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await empA.GetAsync("/api/instrumentos")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await empA.GetAsync("/api/instrumentos/catalogo")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await empA.GetAsync($"/api/instrumentos/{inst.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await empA.GetAsync("/api/baterias")).StatusCode);

        // Empresa B no ve la evaluación de Empresa A
        var listaB = await empB.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        Assert.DoesNotContain(listaB!, e => e.Id == eval.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await empB.GetAsync($"/api/evaluaciones/{eval.Id}/perfil")).StatusCode);

        // Operaciones restringidas siguen bloqueadas con 403 Forbidden para el rol Empresa
        Assert.Equal(HttpStatusCode.Forbidden, (await empA.GetAsync($"/api/evaluaciones/{eval.Id}/validez")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await empA.PostAsJsonAsync("/api/evaluaciones", new AsignarEvaluacionRequest(cand.Id, BateriaId: bateria.Id))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await empA.GetAsync("/api/candidatos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await empA.GetAsync("/api/empresas")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await empA.PostAsJsonAsync("/api/instrumentos", EscenarioEvaluaciones.InstrumentoFicticio("NOPE1"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await empA.PostAsJsonAsync("/api/baterias", new CrearBateriaRequest("No", puesto.Id, [new BateriaInstrumentoEntradaDto(inst.Id, 1)]))).StatusCode);
    }

    [Fact]
    public async Task Reclutador_dueno_crea_empresa_invita_con_rol_cambia_roles_y_protege_ultimo_dueno()
    {
        var anon = factory.CreateClient();
        var emailDueno = $"dueno-{Guid.NewGuid():N}@example.com";
        var cuit = CuitUnico();

        // El registro como Reclutador con razón social y CUIT crea la empresa y lo asigna como Dueño
        var regDuenoResp = await anon.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Valeria",
            apellido = "Dueña",
            email = emailDueno,
            password = "PasswordSegura1",
            aceptaTerminos = true,
            rol = Roles.Reclutador,
            razonSocial = "Estudio Dueño S.A.",
            cuit,
        });
        Assert.Equal(HttpStatusCode.Created, regDuenoResp.StatusCode);
        var authDueno = (await regDuenoResp.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.Equal(Roles.Reclutador, authDueno.Usuario.Rol);
        Assert.Equal(RolesEnEmpresa.Dueno, authDueno.Usuario.RolEnEmpresa);
        Assert.NotNull(authDueno.Usuario.EmpresaId);
        Assert.NotNull(authDueno.Usuario.ReclutadorId);

        // No permite enviar código de invitación junto con creación de empresa
        var conflictResp = await anon.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Otro",
            apellido = "Caso",
            email = $"ambos-{Guid.NewGuid():N}@example.com",
            password = "PasswordSegura1",
            aceptaTerminos = true,
            rol = Roles.Reclutador,
            razonSocial = "Ambas S.A.",
            cuit = CuitUnico(),
            codigoInvitacion = "INV-CUALQUIERA",
        });
        Assert.Equal(HttpStatusCode.BadRequest, conflictResp.StatusCode);

        using var dueno = ClienteConToken(authDueno.Token);

        // Dueño invita un Coordinador y un Reclutador estándar
        var emailCoord = $"coord-{Guid.NewGuid():N}@example.com";
        var invCoordResp = await dueno.PostAsJsonAsync("/api/reclutadores/invitaciones", new
        {
            email = emailCoord,
            nombre = "Mateo",
            apellido = "Coord",
            rolEnEmpresa = RolesEnEmpresa.Coordinador,
        });
        Assert.Equal(HttpStatusCode.Created, invCoordResp.StatusCode);
        var invCoord = (await invCoordResp.Content.ReadFromJsonAsync<InvitacionReclutadorDto>())!;
        Assert.Equal(RolesEnEmpresa.Coordinador, invCoord.RolEnEmpresa);

        var regCoordResp = await anon.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Mateo",
            apellido = "Coord",
            email = emailCoord,
            password = "PasswordSegura1",
            aceptaTerminos = true,
            rol = Roles.Reclutador,
            codigoInvitacion = invCoord.Codigo,
        });
        Assert.Equal(HttpStatusCode.Created, regCoordResp.StatusCode);
        var authCoord = (await regCoordResp.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.Equal(RolesEnEmpresa.Coordinador, authCoord.Usuario.RolEnEmpresa);

        var emailRec = $"rec-std-{Guid.NewGuid():N}@example.com";
        var recStdResp = await dueno.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            null, "Lucía", "Estándar", emailRec, "PasswordSegura1"));
        Assert.Equal(HttpStatusCode.Created, recStdResp.StatusCode);
        var recStd = (await recStdResp.Content.ReadFromJsonAsync<ReclutadorDto>())!;
        Assert.Equal(RolesEnEmpresa.Reclutador, recStd.RolEnEmpresa);

        // Coordinador puede crear puestos y ver equipo, pero no cambiar roles (403)
        using var coord = ClienteConToken(authCoord.Token);
        var puestoCoord = await coord.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(null, "Analista Jr", "Descripción"));
        Assert.Equal(HttpStatusCode.Created, puestoCoord.StatusCode);
        var coordCambiaRol = await coord.PatchAsJsonAsync($"/api/reclutadores/{recStd.Id}/rol", new CambiarRolReclutadorRequest(RolesEnEmpresa.Coordinador));
        Assert.Equal(HttpStatusCode.Forbidden, coordCambiaRol.StatusCode);

        // Reclutador estándar recibe 403 en gestión de equipo e invitaciones
        var loginStd = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest(emailRec, "PasswordSegura1"));
        Assert.Equal(HttpStatusCode.OK, loginStd.StatusCode);
        var authStd = (await loginStd.Content.ReadFromJsonAsync<AuthResponse>())!;
        using var stdClient = ClienteConToken(authStd.Token);
        Assert.Equal(HttpStatusCode.Forbidden, (await stdClient.GetAsync("/api/reclutadores")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await stdClient.GetAsync("/api/reclutadores/invitaciones")).StatusCode);

        // Dueño promueve a Coordinador, protege último Dueño ante autodegradación y permite cambio si hay otro Dueño
        var promoCoord = await dueno.PatchAsJsonAsync($"/api/reclutadores/{recStd.Id}/rol", new CambiarRolReclutadorRequest(RolesEnEmpresa.Coordinador));
        Assert.Equal(HttpStatusCode.OK, promoCoord.StatusCode);
        Assert.Equal(RolesEnEmpresa.Coordinador, (await promoCoord.Content.ReadFromJsonAsync<ReclutadorDto>())!.RolEnEmpresa);

        var autodegradarUnicoDueno = await dueno.PatchAsJsonAsync(
            $"/api/reclutadores/{authDueno.Usuario.ReclutadorId}/rol",
            new CambiarRolReclutadorRequest(RolesEnEmpresa.Reclutador));
        Assert.Equal(HttpStatusCode.BadRequest, autodegradarUnicoDueno.StatusCode);

        var promoDueno = await dueno.PatchAsJsonAsync($"/api/reclutadores/{recStd.Id}/rol", new CambiarRolReclutadorRequest(RolesEnEmpresa.Dueno));
        Assert.Equal(HttpStatusCode.OK, promoDueno.StatusCode);

        var degradarPrimero = await dueno.PatchAsJsonAsync(
            $"/api/reclutadores/{authDueno.Usuario.ReclutadorId}/rol",
            new CambiarRolReclutadorRequest(RolesEnEmpresa.Coordinador));
        Assert.Equal(HttpStatusCode.OK, degradarPrimero.StatusCode);
    }
}
