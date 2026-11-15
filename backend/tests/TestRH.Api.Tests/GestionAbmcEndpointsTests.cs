using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TestRH.Application.Auth;
using TestRH.Application.Gestion;
using TestRH.Application.IA;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Gestion;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

public sealed class GestionAbmcEndpointsTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    private static string CuitUnico()
    {
        var ochoDigitos = Random.Shared.Next(10_000_000, 99_999_999).ToString();
        return Empresa.FormatearConDigitoVerificador("30", ochoDigitos);
    }

    [Fact]
    public async Task Empresas_crud_baja_logica_y_validacion_cuit_y_duplicados()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);

        // 1. CUIT con digito verificador invalido -> 400
        var respCuitInvalido = await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            RazonSocial: "Empresa Invalida S.A.",
            Cuit: "30-71234567-0"));
        Assert.Equal(HttpStatusCode.BadRequest, respCuitInvalido.StatusCode);

        // 2. Crear empresa con CUIT valido -> 201
        var cuitValido = CuitUnico();
        var respCrear = await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            RazonSocial: "Acme Argentina S.A.",
            Cuit: cuitValido,
            EmailCuenta: $"rrhh-{Guid.NewGuid():N}@acme.com.ar",
            PasswordCuenta: "ClaveEmpresa123"));
        Assert.Equal(HttpStatusCode.Created, respCrear.StatusCode);
        var creada = await respCrear.Content.ReadFromJsonAsync<EmpresaDto>();
        Assert.NotNull(creada);
        Assert.Equal(cuitValido, creada!.Cuit);
        Assert.True(creada.Activa);

        // 3. CUIT duplicado -> 400
        var respDuplicada = await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            RazonSocial: "Otra Empresa S.A.",
            Cuit: cuitValido));
        Assert.Equal(HttpStatusCode.BadRequest, respDuplicada.StatusCode);

        // 4. Actualizar empresa
        var respActualizar = await admin.PutAsJsonAsync($"/api/empresas/{creada.Id}", new GuardarEmpresaRequest(
            RazonSocial: "Acme Argentina S.A.U.",
            Cuit: cuitValido));
        Assert.Equal(HttpStatusCode.OK, respActualizar.StatusCode);
        var actualizada = await respActualizar.Content.ReadFromJsonAsync<EmpresaDto>();
        Assert.Equal("Acme Argentina S.A.U.", actualizada!.RazonSocial);

        // 5. Baja logica -> no se elimina de la BD, no aparece en listado por defecto (incluirInactivas = false)
        var respBaja = await admin.PatchAsJsonAsync($"/api/empresas/{creada.Id}/estado", new CambiarEstadoEmpresaRequest(false));
        Assert.Equal(HttpStatusCode.OK, respBaja.StatusCode);
        var inactiva = await respBaja.Content.ReadFromJsonAsync<EmpresaDto>();
        Assert.False(inactiva!.Activa);

        var activas = await admin.GetFromJsonAsync<PaginadoDto<EmpresaDto>>("/api/empresas?pageSize=100&incluirInactivas=false");
        Assert.NotNull(activas);
        Assert.DoesNotContain(activas!.Items, e => e.Id == creada.Id);

        var todas = await admin.GetFromJsonAsync<PaginadoDto<EmpresaDto>>("/api/empresas?pageSize=100&incluirInactivas=true");
        Assert.NotNull(todas);
        Assert.Contains(todas!.Items, e => e.Id == creada.Id && !e.Activa);
    }

    [Fact]
    public async Task Reclutadores_aislamiento_entre_empresas_404_y_baja_logica_bloquea_login()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);

        var cuitA = CuitUnico();
        var cuitB = CuitUnico();

        var empA = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Empresa A S.A.", cuitA))).Content.ReadFromJsonAsync<EmpresaDto>();
        var empB = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Empresa B S.A.", cuitB))).Content.ReadFromJsonAsync<EmpresaDto>();

        var emailRecA = $"lucia-{Guid.NewGuid():N}@empa.com";
        var emailRecB = $"marcos-{Guid.NewGuid():N}@empb.com";

        var recA = await (await admin.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            empA!.Id, "Lucia", "Mendez", emailRecA, "ClaveSegura123"))).Content.ReadFromJsonAsync<ReclutadorDto>();
        var recB = await (await admin.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            empB!.Id, "Marcos", "Paz", emailRecB, "ClaveSegura123"))).Content.ReadFromJsonAsync<ReclutadorDto>();

        Assert.NotNull(recA);
        Assert.NotNull(recB);

        // Cliente rol Empresa A (con claim empresa_id de Empresa A)
        using var clienteEmpresaA = EscenarioEvaluaciones.ClienteConRol(
            factory, Roles.Empresa, empresaId: empA.Id);

        // Empresa A lista reclutadores -> solo ve los de Empresa A
        var listaVisiblesA = await clienteEmpresaA.GetFromJsonAsync<PaginadoDto<ReclutadorDto>>("/api/reclutadores");
        Assert.Single(listaVisiblesA!.Items);
        Assert.Equal(recA!.Id, listaVisiblesA.Items[0].Id);

        // Empresa A intenta acceder o modificar Reclutador B -> 404 Not Found
        var getRecB = await clienteEmpresaA.GetAsync($"/api/reclutadores/{recB!.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getRecB.StatusCode);

        var putRecB = await clienteEmpresaA.PutAsJsonAsync($"/api/reclutadores/{recB.Id}", new EditarReclutadorRequest(
            "Intruso", "Intruso"));
        Assert.Equal(HttpStatusCode.NotFound, putRecB.StatusCode);

        // Baja logica del reclutador A impide iniciar sesion
        var respBajaRecA = await admin.PatchAsJsonAsync($"/api/reclutadores/{recA.Id}/estado", new CambiarEstadoReclutadorRequest(false));
        Assert.Equal(HttpStatusCode.OK, respBajaRecA.StatusCode);

        using var anon = factory.CreateClient();
        var respLogin = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest(emailRecA, "ClaveSegura123"));
        Assert.Equal(HttpStatusCode.Unauthorized, respLogin.StatusCode);
    }

    [Fact]
    public async Task Candidatos_alta_paginado_auditoria_y_vinculacion_por_documento_sin_filtrar_otras_empresas()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);

        var cuitA = CuitUnico();
        var cuitB = CuitUnico();
        var empA = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Consultora A S.A.", cuitA))).Content.ReadFromJsonAsync<EmpresaDto>();
        var empB = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Consultora B S.A.", cuitB))).Content.ReadFromJsonAsync<EmpresaDto>();

        var recA = await (await admin.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            empA!.Id, "Sofia", "Ruiz", $"sofia-{Guid.NewGuid():N}@consa.com", "ClaveSegura123"))).Content.ReadFromJsonAsync<ReclutadorDto>();
        var recB = await (await admin.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            empB!.Id, "Diego", "Torres", $"diego-{Guid.NewGuid():N}@consb.com", "ClaveSegura123"))).Content.ReadFromJsonAsync<ReclutadorDto>();

        using var clienteRecA = EscenarioEvaluaciones.ClienteConRol(
            factory, Roles.Reclutador, empresaId: empA.Id, reclutadorId: recA!.Id);
        using var clienteRecB = EscenarioEvaluaciones.ClienteConRol(
            factory, Roles.Reclutador, empresaId: empB.Id, reclutadorId: recB!.Id);

        var dniUnico = Random.Shared.Next(20_000_000, 49_999_999).ToString();

        // Alta de candidato con documento en Empresa A
        var respCrear = await clienteRecA.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
            Nombre: "Valeria",
            Apellido: "Sosa",
            Email: $"valeria-{Guid.NewGuid():N}@correo.com",
            Password: "ClaveCandidata123",
            TipoDocumento: "DNI",
            NumeroDocumento: dniUnico,
            Telefono: "11-3333-4444"));
        Assert.Equal(HttpStatusCode.Created, respCrear.StatusCode);
        var creado = await respCrear.Content.ReadFromJsonAsync<CandidatoDto>();
        Assert.NotNull(creado);
        Assert.Equal(dniUnico, creado!.NumeroDocumento);

        // Reclutador B antes de vincular al candidato NO puede verlo (404 Not Found)
        var getAntesVincular = await clienteRecB.GetAsync($"/api/candidatos/{creado.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getAntesVincular.StatusCode);

        // Reclutador B da de alta con el mismo documento -> D-06 vincula al candidato existente a su proceso sin revelar procesos de Empresa A
        var respVincular = await clienteRecB.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
            Nombre: "Valeria",
            Apellido: "Sosa",
            Email: $"otro-{Guid.NewGuid():N}@correo.com",
            Password: null,
            TipoDocumento: "DNI",
            NumeroDocumento: dniUnico,
            Telefono: null));
        Assert.Equal(HttpStatusCode.Created, respVincular.StatusCode);
        var vinculado = await respVincular.Content.ReadFromJsonAsync<CandidatoDto>();
        Assert.Equal(creado.Id, vinculado!.Id);

        // Listado paginado para la vista de Gestion (/api/candidatos?page=1&pageSize=10)
        var pagina = await clienteRecA.GetFromJsonAsync<PaginadoDto<CandidatoDto>>("/api/candidatos?page=1&pageSize=10");
        Assert.NotNull(pagina);
        Assert.Contains(pagina!.Items, c => c.Id == creado.Id);

        // Verificar que la bitacora de auditoria registro la creacion y vinculacion del candidato sin PII
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var bitacora = await db.BitacorasAuditoria.ToListAsync();
        Assert.Contains(bitacora, b => b.Entidad == "Candidato" && b.EntidadId == creado.Id);
    }

    [Fact]
    public async Task Puestos_y_perfil_requerido_validacion_catalogo_versionado_auditoria_y_baja_logica()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);

        var empA = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Empresa Puestos A S.A.", CuitUnico()))).Content.ReadFromJsonAsync<EmpresaDto>();
        var empB = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Empresa Puestos B S.A.", CuitUnico()))).Content.ReadFromJsonAsync<EmpresaDto>();

        using var clienteEmpA = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Empresa, empresaId: empA!.Id);
        using var clienteEmpB = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Empresa, empresaId: empB!.Id);
        using var clienteRecA = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Reclutador, empresaId: empA.Id);

        // 1. Crear puesto en Empresa A
        var respPuesto = await clienteEmpA.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(
            null, "Analista de Selección", "Gestión integral de procesos de selección"));
        Assert.Equal(HttpStatusCode.Created, respPuesto.StatusCode);
        var puesto = await respPuesto.Content.ReadFromJsonAsync<PuestoDto>();
        Assert.NotNull(puesto);
        Assert.Equal(empA.Id, puesto!.EmpresaId);

        // 2. Validación de perfil: ValorMin > ValorMax -> 400
        var respMinMayorMax = await clienteEmpA.PutAsJsonAsync($"/api/puestos/{puesto.Id}/perfil", new[]
        {
            new PuestoDimensionDto("CPS-FICT", "TRAB_EQUIPO", 9m, 4m),
        });
        Assert.Equal(HttpStatusCode.BadRequest, respMinMayorMax.StatusCode);

        // 3. Validación de perfil: instrumento o dimensión inexistente en catálogo (C-8) -> 400
        var respInexistente = await clienteEmpA.PutAsJsonAsync($"/api/puestos/{puesto.Id}/perfil", new[]
        {
            new PuestoDimensionDto("CPS-FICT", "DIM_INEXISTENTE", 2m, 6m),
        });
        Assert.Equal(HttpStatusCode.BadRequest, respInexistente.StatusCode);

        // 4. Guardar perfil válido contra el instrumento semilla CPS-FICT -> 200
        var respPerfilOk = await clienteEmpA.PutAsJsonAsync($"/api/puestos/{puesto.Id}/perfil", new[]
        {
            new PuestoDimensionDto("CPS-FICT", "TRAB_EQUIPO", 5m, 8m),
            new PuestoDimensionDto("CPS-FICT", "ORIENT_RES", 4m, 7m),
        });
        Assert.Equal(HttpStatusCode.OK, respPerfilOk.StatusCode);
        var perfilGuardado = await respPerfilOk.Content.ReadFromJsonAsync<IReadOnlyList<PuestoDimensionDto>>();
        Assert.Equal(2, perfilGuardado!.Count);

        // 5. Verificar contratos C-3 (IPerfilRequeridoLectura) y C-2 (IPostulacionLectura.ObtenerPuestoAsync)
        using (var scope = factory.Services.CreateScope())
        {
            var perfilLectura = scope.ServiceProvider.GetRequiredService<IPerfilRequeridoLectura>();
            var rangos = await perfilLectura.ObtenerPorPuestoAsync(puesto.Id);
            Assert.Equal(2, rangos.Count);
            Assert.Contains(rangos, r => r.InstrumentoCodigo == "CPS-FICT" && r.DimensionCodigo == "TRAB_EQUIPO" && r.ValorMin == 5m && r.ValorMax == 8m);

            var postulacionLectura = scope.ServiceProvider.GetRequiredService<IPostulacionLectura>();
            var puestoLectura = await postulacionLectura.ObtenerPuestoAsync(puesto.Id);
            Assert.NotNull(puestoLectura);
            Assert.Equal(empA.Id, puestoLectura!.EmpresaId);
            Assert.True(puestoLectura.Activo);
        }

        // 6. ADR 0002: al crear una nueva versión de un instrumento, el perfil vinculado por código sigue vigente sin romperse
        var codigoInst = $"INST-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var v1 = await (await clienteRecA.PostAsJsonAsync("/api/instrumentos", EscenarioEvaluaciones.InstrumentoFicticio(codigoInst)))
            .Content.ReadFromJsonAsync<InstrumentoDetalleDto>();
        Assert.Equal(1, v1!.Version);

        var respPerfilV1 = await clienteEmpA.PutAsJsonAsync($"/api/puestos/{puesto.Id}/perfil", new[]
        {
            new PuestoDimensionDto(codigoInst, "ORDEN", 2m, 4m),
        });
        Assert.Equal(HttpStatusCode.OK, respPerfilV1.StatusCode);

        // Crear versión 2 del mismo código de instrumento
        var v2 = await (await clienteRecA.PostAsJsonAsync("/api/instrumentos", EscenarioEvaluaciones.InstrumentoFicticio(codigoInst)))
            .Content.ReadFromJsonAsync<InstrumentoDetalleDto>();
        Assert.Equal(2, v2!.Version);

        var perfilTrasV2 = await clienteEmpA.GetFromJsonAsync<IReadOnlyList<PuestoDimensionDto>>($"/api/puestos/{puesto.Id}/perfil");
        Assert.Single(perfilTrasV2!);
        Assert.Equal(codigoInst, perfilTrasV2![0].InstrumentoCodigo);

        // 7. Aislamiento entre empresas: Empresa B recibe 404 Not Found sobre el puesto y perfil de Empresa A
        Assert.Equal(HttpStatusCode.NotFound, (await clienteEmpB.GetAsync($"/api/puestos/{puesto.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteEmpB.GetAsync($"/api/puestos/{puesto.Id}/perfil")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteEmpB.PutAsJsonAsync($"/api/puestos/{puesto.Id}", new EditarPuestoRequest("Intruso", "Intruso"))).StatusCode);

        // 8. Si el puesto tiene postulaciones asociadas, no permite eliminación física (400), pero sí baja lógica (Activo = false)
        var respCand = await clienteRecA.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
            "Lucia", "Gomez", $"lucia-puesto-{Guid.NewGuid():N}@correo.com", "Clave1234", "DNI",
            Random.Shared.Next(20_000_000, 49_999_999).ToString(), null, puesto.Id));
        Assert.Equal(HttpStatusCode.Created, respCand.StatusCode);

        var respDeleteConPostulacion = await clienteEmpA.DeleteAsync($"/api/puestos/{puesto.Id}");
        Assert.Equal(HttpStatusCode.BadRequest, respDeleteConPostulacion.StatusCode);

        var respBajaLogica = await clienteEmpA.PatchAsJsonAsync($"/api/puestos/{puesto.Id}/estado", new CambiarEstadoPuestoRequest(false));
        Assert.Equal(HttpStatusCode.OK, respBajaLogica.StatusCode);
        var puestoInactivo = await respBajaLogica.Content.ReadFromJsonAsync<PuestoDto>();
        Assert.False(puestoInactivo!.Activo);

        // 9. Verificar auditoría de modificación de perfil requerido
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.BitacorasAuditoria.AnyAsync(b => b.Entidad == "Puesto" && b.EntidadId == puesto.Id));
        }
    }

    [Fact]
    public async Task Postulaciones_ciclo_de_vida_duplicados_aislamiento_atomicidad_y_contrato_C2()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);

        var empA = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Empresa Postulaciones A S.A.", CuitUnico()))).Content.ReadFromJsonAsync<EmpresaDto>();
        var empB = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Empresa Postulaciones B S.A.", CuitUnico()))).Content.ReadFromJsonAsync<EmpresaDto>();

        var recA = await (await admin.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            empA!.Id, "Paula", "Diaz", $"paula-{Guid.NewGuid():N}@empa.com", "ClaveSegura123"))).Content.ReadFromJsonAsync<ReclutadorDto>();

        using var clienteRecA = EscenarioEvaluaciones.ClienteConRol(
            factory, Roles.Reclutador, empresaId: empA.Id, reclutadorId: recA!.Id);
        using var clienteRecB = EscenarioEvaluaciones.ClienteConRol(
            factory, Roles.Reclutador, empresaId: empB!.Id);

        var puestoActivo = await (await clienteRecA.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(
            null, "Desarrollador Backend", "APIs .NET 10"))).Content.ReadFromJsonAsync<PuestoDto>();
        var puestoInactivo = await (await clienteRecA.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(
            null, "Puesto Cerrado", "Puesto inactivo"))).Content.ReadFromJsonAsync<PuestoDto>();
        await clienteRecA.PatchAsJsonAsync($"/api/puestos/{puestoInactivo!.Id}/estado", new CambiarEstadoPuestoRequest(false));

        // 1. Atomicidad (IUnidadDeTrabajo): si se da de alta un candidato junto con una postulación a un puesto inactivo,
        // falla la operación y NO queda el candidato huérfano en la base de datos.
        var emailFallido = $"huerfano-{Guid.NewGuid():N}@correo.com";
        var dniFallido = Random.Shared.Next(20_000_000, 49_999_999).ToString();
        var respAtomicoFalla = await clienteRecA.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
            "Pedro", "Huerfano", emailFallido, "Clave1234", "DNI", dniFallido, null, puestoInactivo.Id));
        Assert.Equal(HttpStatusCode.BadRequest, respAtomicoFalla.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(await db.Candidatos.AnyAsync(c => c.NumeroDocumento == dniFallido));
        }

        // 2. Alta de candidato y creación de postulación explícita en un segundo puesto
        var candidato = await (await clienteRecA.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
            "Martin", "Vega", $"martin-{Guid.NewGuid():N}@correo.com", "Clave1234", "DNI",
            Random.Shared.Next(20_000_000, 49_999_999).ToString(), null))).Content.ReadFromJsonAsync<CandidatoDto>();

        var respPost = await clienteRecA.PostAsJsonAsync("/api/postulaciones", new CrearPostulacionRequest(
            puestoActivo!.Id, candidato!.Id));
        Assert.Equal(HttpStatusCode.Created, respPost.StatusCode);
        var postulacion = await respPost.Content.ReadFromJsonAsync<PostulacionDto>();
        Assert.NotNull(postulacion);
        Assert.Equal(Postulacion.Registrada, postulacion!.Estado);

        // 3. Postulación duplicada al mismo puesto por el mismo candidato -> 400
        var respDuplicada = await clienteRecA.PostAsJsonAsync("/api/postulaciones", new CrearPostulacionRequest(
            puestoActivo.Id, candidato.Id));
        Assert.Equal(HttpStatusCode.BadRequest, respDuplicada.StatusCode);

        // 4. Transiciones válidas: Registrada -> EnEvaluacion -> Evaluada -> EnEntrevista -> Cerrada
        foreach (var siguiente in new[] { Postulacion.EnEvaluacion, Postulacion.Evaluada, Postulacion.EnEntrevista, Postulacion.Cerrada })
        {
            var r = await clienteRecA.PatchAsJsonAsync($"/api/postulaciones/{postulacion.Id}/estado", new CambiarEstadoPostulacionRequest(siguiente));
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            var act = await r.Content.ReadFromJsonAsync<PostulacionDto>();
            Assert.Equal(siguiente, act!.Estado);
        }

        // 5. Transición inválida: Cerrada -> EnEvaluacion -> 400
        var respInvalida = await clienteRecA.PatchAsJsonAsync(
            $"/api/postulaciones/{postulacion.Id}/estado",
            new CambiarEstadoPostulacionRequest(Postulacion.EnEvaluacion));
        Assert.Equal(HttpStatusCode.BadRequest, respInvalida.StatusCode);

        // 6. Aislamiento entre empresas: Reclutador B recibe 404 Not Found
        Assert.Equal(HttpStatusCode.NotFound, (await clienteRecB.GetAsync($"/api/postulaciones/{postulacion.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteRecB.PatchAsJsonAsync(
            $"/api/postulaciones/{postulacion.Id}/estado",
            new CambiarEstadoPostulacionRequest(Postulacion.Cerrada))).StatusCode);

        // 7. Contrato C-2 (IPostulacionLectura) devuelve EmpresaId del puesto y Estado actual sin datos personales
        using (var scope = factory.Services.CreateScope())
        {
            var c2 = scope.ServiceProvider.GetRequiredService<IPostulacionLectura>();
            var lectura = await c2.ObtenerAsync(postulacion.Id);
            Assert.NotNull(lectura);
            Assert.Equal(empA.Id, lectura!.EmpresaId);
            Assert.Equal(puestoActivo.Id, lectura.PuestoId);
            Assert.Equal(candidato.Id, lectura.CandidatoId);
            Assert.Equal(Postulacion.Cerrada, lectura.Estado);
        }
    }

    [Fact]
    public async Task Consentimiento_vigente_rechaza_aceptacion_parcial_persiste_y_audita_contrato_C4()
    {
        var (clienteCandidato, sesion) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var candidatoId = sesion.Usuario.CandidatoId!.Value;

        // 1. Consultar consentimiento vigente antes de aceptar -> Aceptado = false
        var estadoInicial = await clienteCandidato.GetFromJsonAsync<EstadoConsentimientoDto>("/api/consentimiento/vigente");
        Assert.NotNull(estadoInicial);
        Assert.False(estadoInicial!.Aceptado);
        Assert.Equal("1.0", estadoInicial.VersionTexto);

        // 2. Aceptacion parcial (solo tratamiento de datos o solo aviso IA) -> 400 Bad Request
        var rParcial1 = await clienteCandidato.PostAsJsonAsync("/api/consentimiento", new RegistrarConsentimientoRequest(true, false));
        Assert.Equal(HttpStatusCode.BadRequest, rParcial1.StatusCode);

        var rParcial2 = await clienteCandidato.PostAsJsonAsync("/api/consentimiento", new RegistrarConsentimientoRequest(false, true));
        Assert.Equal(HttpStatusCode.BadRequest, rParcial2.StatusCode);

        // 3. Aceptacion completa -> 200 OK y contrato C-4 devuelve true
        var rOk = await clienteCandidato.PostAsJsonAsync("/api/consentimiento", new RegistrarConsentimientoRequest(true, true));
        Assert.Equal(HttpStatusCode.OK, rOk.StatusCode);
        var estadoAceptado = await rOk.Content.ReadFromJsonAsync<EstadoConsentimientoDto>();
        Assert.True(estadoAceptado!.Aceptado);
        Assert.NotNull(estadoAceptado.FechaAceptacion);

        using (var scope = factory.Services.CreateScope())
        {
            var c4 = scope.ServiceProvider.GetRequiredService<IConsentimientoVerificador>();
            Assert.True(await c4.TieneConsentimientoVigenteAsync(candidatoId));

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.BitacorasAuditoria.AnyAsync(b => b.Entidad == "ConsentimientoInformado"));
        }
    }

    [Fact]
    public async Task Tablero_reclutador_aislamiento_entre_empresas_filtros_combinados_y_rendimiento_menor_a_2s()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);

        var empA = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Empresa Tablero A S.A.", CuitUnico()))).Content.ReadFromJsonAsync<EmpresaDto>();
        var empB = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Empresa Tablero B S.A.", CuitUnico()))).Content.ReadFromJsonAsync<EmpresaDto>();

        var recA = await (await admin.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            empA!.Id, "Clara", "Mora", $"clara-{Guid.NewGuid():N}@empa.com", "ClaveSegura123"))).Content.ReadFromJsonAsync<ReclutadorDto>();
        var recB = await (await admin.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            empB!.Id, "Bruno", "Lagos", $"bruno-{Guid.NewGuid():N}@empb.com", "ClaveSegura123"))).Content.ReadFromJsonAsync<ReclutadorDto>();

        using var clienteRecA = EscenarioEvaluaciones.ClienteConRol(
            factory, Roles.Reclutador, empresaId: empA.Id, reclutadorId: recA!.Id);
        using var clienteRecB = EscenarioEvaluaciones.ClienteConRol(
            factory, Roles.Reclutador, empresaId: empB.Id, reclutadorId: recB!.Id);

        var puestoA1 = await (await clienteRecA.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(
            null, "Ingeniero de Datos", "Pipelines y ETL"))).Content.ReadFromJsonAsync<PuestoDto>();
        var puestoA2 = await (await clienteRecA.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(
            null, "Analista Funcional", "Relevamiento"))).Content.ReadFromJsonAsync<PuestoDto>();
        var puestoB1 = await (await clienteRecB.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(
            null, "Puesto Ajeno B", "Confidencial B"))).Content.ReadFromJsonAsync<PuestoDto>();

        // Sembrar conjunto representativo de candidatos y postulaciones en Empresa A y Empresa B
        for (var i = 1; i <= 15; i++)
        {
            var dniA = Random.Shared.Next(20_000_000, 49_999_999).ToString();
            var puestoDestino = i % 2 == 0 ? puestoA1!.Id : puestoA2!.Id;
            await clienteRecA.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
                $"CandidatoA{i}", $"ApellidoA{i}", $"canda-{i}-{Guid.NewGuid():N}@test.com",
                "Clave1234", "DNI", dniA, null, puestoDestino));
        }

        var dniB = Random.Shared.Next(20_000_000, 49_999_999).ToString();
        await clienteRecB.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
            "CandidatoB", "ApellidoB", $"candb-{Guid.NewGuid():N}@test.com",
            "Clave1234", "DNI", dniB, null, puestoB1!.Id));

        // 1. Consulta paginada con medición de rendimiento (< 2 s, RNF-04)
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var paginaA = await clienteRecA.GetFromJsonAsync<PaginadoDto<FilaTableroDto>>("/api/tablero?page=1&pageSize=10");
        sw.Stop();

        Assert.NotNull(paginaA);
        Assert.Equal(15, paginaA!.Total);
        Assert.Equal(10, paginaA.Items.Count);
        Assert.All(paginaA.Items, f => Assert.Equal(empA.Id, f.EmpresaId));
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(2), $"El tablero tardó {sw.Elapsed.TotalMilliseconds:F0} ms (máximo 2000 ms).");

        // 2. Filtro combinado por puesto y texto de candidato
        var filtrado = await clienteRecA.GetFromJsonAsync<PaginadoDto<FilaTableroDto>>(
            $"/api/tablero?puestoId={puestoA1!.Id}&candidato=CandidatoA2");
        Assert.Single(filtrado!.Items);
        Assert.Equal("CandidatoA2", filtrado.Items[0].CandidatoNombre);

        // 3. Aislamiento estricto: Reclutador A pasa el puestoId de Empresa B y recibe 0 filas
        var intentoCruzarEmpresa = await clienteRecA.GetFromJsonAsync<PaginadoDto<FilaTableroDto>>(
            $"/api/tablero?puestoId={puestoB1.Id}");
        Assert.Empty(intentoCruzarEmpresa!.Items);
        Assert.Equal(0, intentoCruzarEmpresa.Total);
    }

    [Fact]
    public async Task Solicitudes_derechos_acceso_rectificacion_y_supresion_anonimizacion_ADR0004()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var (reclutador, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (clienteCandidato, sesionCand) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var candidatoId = sesionCand.Usuario.CandidatoId!.Value;
        var emailOriginal = sesionCand.Usuario.Email;

        // Asignar y rendir una evaluación completa para comprobar que psicometria se preserva tras la supresión
        var asignada = await EscenarioEvaluaciones.AsignarAsync(reclutador, sesionCand.Usuario);
        var urlEval = $"/api/mis-evaluaciones/{asignada.Id}";
        var iniciada = await (await clienteCandidato.PostAsJsonAsync($"{urlEval}/iniciar", new IniciarEvaluacionRequest(true, true)))
            .Content.ReadFromJsonAsync<EvaluacionParaRendirDto>();
        foreach (var item in iniciada!.Items)
        {
            await clienteCandidato.PutAsJsonAsync($"{urlEval}/respuestas", new GuardarRespuestaRequest(item.Id, item.Opciones[0].Id, 750));
        }
        var envio = await clienteCandidato.PostAsync($"{urlEval}/enviar", null);
        Assert.Equal(HttpStatusCode.OK, envio.StatusCode);

        // 1. Derecho de Acceso: exportar mis datos (/api/mis-datos/exportar)
        var exportacion = await clienteCandidato.GetFromJsonAsync<ExportacionDatosCandidatoDto>("/api/mis-datos/exportar");
        Assert.NotNull(exportacion);
        Assert.Equal(candidatoId, exportacion!.CandidatoId);
        Assert.Equal(emailOriginal, exportacion.Email);
        Assert.NotEmpty(exportacion.Consentimientos);
        Assert.NotEmpty(exportacion.Postulaciones);
        Assert.Contains(exportacion.Evaluaciones, e => e.EvaluacionId == asignada.Id);

        // 2. Derecho de Rectificación: presentar solicitud y resolverla actualizando datos del candidato
        var dniRectificado = Random.Shared.Next(20_000_000, 49_999_999).ToString();
        var rSolRect = await clienteCandidato.PostAsJsonAsync("/api/solicitudes-derechos", new CrearSolicitudDerechosRequest(
            TiposSolicitudDerechos.Rectificacion,
            "Solicito actualizar documento y teléfono."));
        Assert.Equal(HttpStatusCode.Created, rSolRect.StatusCode);
        var solRect = await rSolRect.Content.ReadFromJsonAsync<SolicitudDerechosDto>();

        var rResolverRect = await admin.PatchAsJsonAsync($"/api/solicitudes-derechos/{solRect!.Id}", new ResolverSolicitudDerechosRequest(
            EstadosSolicitudDerechos.Resuelta,
            "Datos rectificados según solicitud.",
            new DatosRectificacionDto("NombreRectificado", "ApellidoRectificado", "DNI", dniRectificado, "11-7777-8888")));
        Assert.Equal(HttpStatusCode.OK, rResolverRect.StatusCode);

        // 3. Derecho de Supresión (ADR 0004): presentar solicitud
        var rSolSup = await clienteCandidato.PostAsJsonAsync("/api/solicitudes-derechos", new CrearSolicitudDerechosRequest(
            TiposSolicitudDerechos.Supresion,
            "Solicito la supresión de mis datos personales."));
        Assert.Equal(HttpStatusCode.Created, rSolSup.StatusCode);
        var solSup = await rSolSup.Content.ReadFromJsonAsync<SolicitudDerechosDto>();

        // 3a. Si la transacción de supresión falla a mitad de camino, Candidato conserva sus datos y la solicitud sigue Pendiente
        using (var scopeFallo = factory.Services.CreateScope())
        {
            var dbFallo = scopeFallo.ServiceProvider.GetRequiredService<AppDbContext>();
            var servicioFallo = scopeFallo.ServiceProvider.GetRequiredService<DerechosDatosService>();
            var candEntidad = await dbFallo.Candidatos.FirstAsync(c => c.Id == candidatoId);
            var solEntidad = await dbFallo.SolicitudesDerechos.FirstAsync(s => s.Id == solSup!.Id);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                servicioFallo.EjecutarSupresionTransaccionalAsync(
                    candEntidad,
                    solEntidad,
                    DateTime.UtcNow,
                    "Intento fallido",
                    CancellationToken.None,
                    _ => throw new InvalidOperationException("Falla simulada a mitad de la supresión.")));
        }

        using (var scopeVerifFallo = factory.Services.CreateScope())
        {
            var dbVerif = scopeVerifFallo.ServiceProvider.GetRequiredService<AppDbContext>();
            var candIntacto = await dbVerif.Candidatos.AsNoTracking().FirstAsync(c => c.Id == candidatoId);
            var solIntacta = await dbVerif.SolicitudesDerechos.AsNoTracking().FirstAsync(s => s.Id == solSup!.Id);
            Assert.False(candIntacto.Anonimizado);
            Assert.Equal("NombreRectificado", candIntacto.Nombre);
            Assert.Equal(EstadosSolicitudDerechos.Pendiente, solIntacta.Estado);
        }

        // 3b. Resolver la solicitud de supresión exitosamente
        var rResolverSup = await admin.PatchAsJsonAsync($"/api/solicitudes-derechos/{solSup!.Id}", new ResolverSolicitudDerechosRequest(
            EstadosSolicitudDerechos.Resuelta,
            "Anonimización completada conforme a ADR 0004."));
        Assert.Equal(HttpStatusCode.OK, rResolverSup.StatusCode);

        // Verificar efectos de la supresión en todos los esquemas
        using (var scopeFinal = factory.Services.CreateScope())
        {
            var db = scopeFinal.ServiceProvider.GetRequiredService<AppDbContext>();

            var candAnon = await db.Candidatos.AsNoTracking().FirstAsync(c => c.Id == candidatoId);
            Assert.True(candAnon.Anonimizado);
            Assert.NotNull(candAnon.FechaAnonimizacion);
            Assert.Null(candAnon.Nombre);
            Assert.Null(candAnon.Apellido);
            Assert.Null(candAnon.TipoDocumento);
            Assert.Null(candAnon.NumeroDocumento);
            Assert.Null(candAnon.Telefono);

            var usuarioAnon = await db.Users.AsNoTracking().FirstAsync(u => u.Id == sesionCand.Usuario.Id);
            Assert.NotEqual(emailOriginal, usuarioAnon.Email);
            Assert.StartsWith("anonimizado-", usuarioAnon.Email);

            // Los registros de psicometria permanecen intactos
            Assert.True(await db.Evaluaciones.AsNoTracking().AnyAsync(e => e.Id == asignada.Id));
            Assert.True(await db.Respuestas.AsNoTracking().AnyAsync(r => r.EvaluacionId == asignada.Id));
            Assert.True(await db.Puntajes.AsNoTracking().AnyAsync(p => p.EvaluacionId == asignada.Id));
            Assert.True(await db.ResultadosValidez.AsNoTracking().AnyAsync(v => v.EvaluacionId == asignada.Id));

            // Bitácora de auditoría contiene la entrada de supresión sin datos personales
            var entradaSupresion = await db.BitacorasAuditoria.AsNoTracking()
                .FirstOrDefaultAsync(b => b.Entidad == "Candidato" && b.EntidadId == candidatoId && b.Accion == "Anonimizacion");
            Assert.NotNull(entradaSupresion);
            Assert.DoesNotContain(emailOriginal, entradaSupresion!.Detalle);
            Assert.DoesNotContain(dniRectificado, entradaSupresion.Detalle);
        }

        // El candidato anonimizado ya no puede iniciar sesión
        using var anon = factory.CreateClient();
        var respLogin = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest(emailOriginal, EscenarioEvaluaciones.Password));
        Assert.Equal(HttpStatusCode.Unauthorized, respLogin.StatusCode);
    }

    [Fact]
    public async Task Reuniones_agendar_reprogramar_cancelar_aislamiento_404_y_auditoria()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);

        var empA = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Empresa Reuniones A S.A.", CuitUnico()))).Content.ReadFromJsonAsync<EmpresaDto>();
        var empB = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Empresa Reuniones B S.A.", CuitUnico()))).Content.ReadFromJsonAsync<EmpresaDto>();

        var recA = await (await admin.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            empA!.Id, "Elena", "Castro", $"elena-{Guid.NewGuid():N}@empa.com", "ClaveSegura123"))).Content.ReadFromJsonAsync<ReclutadorDto>();

        using var clienteRecA = EscenarioEvaluaciones.ClienteConRol(
            factory, Roles.Reclutador, empresaId: empA.Id, reclutadorId: recA!.Id);
        using var clienteRecB = EscenarioEvaluaciones.ClienteConRol(
            factory, Roles.Reclutador, empresaId: empB!.Id);

        var puestoA = await (await clienteRecA.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(
            null, "Arquitecto de Software", "Diseño de sistemas"))).Content.ReadFromJsonAsync<PuestoDto>();

        var candidato = await (await clienteRecA.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
            "Federico", "Luna", $"fede-{Guid.NewGuid():N}@correo.com", "Clave1234", "DNI",
            Random.Shared.Next(20_000_000, 49_999_999).ToString(), null, puestoA!.Id))).Content.ReadFromJsonAsync<CandidatoDto>();

        var postulaciones = await clienteRecA.GetFromJsonAsync<PaginadoDto<PostulacionDto>>(
            $"/api/postulaciones?puestoId={puestoA.Id}&candidatoId={candidato!.Id}");
        var postulacionId = postulaciones!.Items[0].Id;

        // 1. Agendar reunión Virtual -> 201 Created
        var fechaInicial = DateTime.UtcNow.AddDays(3);
        var rCrear = await clienteRecA.PostAsJsonAsync("/api/reuniones", new CrearReunionRequest(
            postulacionId, fechaInicial, ModalidadesReunion.Virtual));
        Assert.Equal(HttpStatusCode.Created, rCrear.StatusCode);
        var reunion = await rCrear.Content.ReadFromJsonAsync<ReunionDto>();
        Assert.NotNull(reunion);
        Assert.Equal(EstadosReunion.Programada, reunion!.Estado);
        Assert.NotEmpty(reunion.ParticipantesUsuarioIds);

        // 2. Reprogramar reunión -> 200 OK (Estado = Reprogramada)
        var rReprog = await clienteRecA.PutAsJsonAsync($"/api/reuniones/{reunion.Id}", new EditarReunionRequest(
            fechaInicial.AddDays(1), ModalidadesReunion.Presencial));
        Assert.Equal(HttpStatusCode.OK, rReprog.StatusCode);
        var reprogramada = await rReprog.Content.ReadFromJsonAsync<ReunionDto>();
        Assert.Equal(EstadosReunion.Reprogramada, reprogramada!.Estado);
        Assert.Equal(ModalidadesReunion.Presencial, reprogramada.Modalidad);

        // 3. Aislamiento entre empresas: Reclutador B recibe 404 Not Found
        Assert.Equal(HttpStatusCode.NotFound, (await clienteRecB.GetAsync($"/api/reuniones?postulacionId={postulacionId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteRecB.PutAsJsonAsync($"/api/reuniones/{reunion.Id}", new EditarReunionRequest(fechaInicial, ModalidadesReunion.Virtual))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteRecB.DeleteAsync($"/api/reuniones/{reunion.Id}")).StatusCode);

        // 4. Cancelar reunión -> 200 OK (Estado = Cancelada)
        var rCancelar = await clienteRecA.DeleteAsync($"/api/reuniones/{reunion.Id}");
        Assert.Equal(HttpStatusCode.OK, rCancelar.StatusCode);
        var cancelada = await rCancelar.Content.ReadFromJsonAsync<ReunionDto>();
        Assert.Equal(EstadosReunion.Cancelada, cancelada!.Estado);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(3, await db.BitacorasAuditoria.CountAsync(b => b.Entidad == "Reunion" && b.EntidadId == reunion.Id));
        }
    }

    [Fact]
    public async Task Candidato_autoregistrado_se_vincula_por_email_sin_duplicar_cuenta()
    {
        using var anon = factory.CreateClient();
        var email = $"auto-{Guid.NewGuid():N}@correo.com";
        var rReg = await anon.PostAsJsonAsync("/api/auth/registro", new RegistroRequest(
            "Camila", "Sosa", email, "ClaveSegura123", true, Roles.Candidato));
        Assert.Equal(HttpStatusCode.Created, rReg.StatusCode);
        var auth = await rReg.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth?.Usuario.CandidatoId);

        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var emp = await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest(
            "Empresa Vinculo Email S.A.", CuitUnico()))).Content.ReadFromJsonAsync<EmpresaDto>();
        var rec = await (await admin.PostAsJsonAsync("/api/reclutadores", new CrearReclutadorRequest(
            emp!.Id, "Lucia", "Mendez", $"lucia-{Guid.NewGuid():N}@empa.com", "ClaveSegura123"))).Content.ReadFromJsonAsync<ReclutadorDto>();

        using var clienteRec = EscenarioEvaluaciones.ClienteConRol(
            factory, Roles.Reclutador, empresaId: emp.Id, reclutadorId: rec!.Id);
        var puesto = await (await clienteRec.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(
            null, "Analista QA", "Pruebas automatizadas"))).Content.ReadFromJsonAsync<PuestoDto>();

        var rVincular = await clienteRec.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
            "Camila", "Sosa", email, PuestoId: puesto!.Id));
        Assert.Equal(HttpStatusCode.Created, rVincular.StatusCode);
        var cand = await rVincular.Content.ReadFromJsonAsync<CandidatoDto>();
        Assert.Equal(auth!.Usuario.CandidatoId, cand!.Id);

        var candsEmpresa = await clienteRec.GetFromJsonAsync<PaginadoDto<CandidatoDto>>("/api/candidatos?page=1&pageSize=20");
        Assert.Contains(candsEmpresa!.Items, c => c.Id == auth.Usuario.CandidatoId);

        var postsEmpresa = await clienteRec.GetFromJsonAsync<PaginadoDto<PostulacionDto>>(
            $"/api/postulaciones?puestoId={puesto.Id}&candidatoId={auth.Usuario.CandidatoId}");
        Assert.Single(postsEmpresa!.Items);
    }

    [Fact]
    public async Task DemoSeeder_siembra_operacion_completa_e_idempotente_para_reclutador_demo()
    {
        const string claveDemo = "Hola1234";
        var seeder = new DemoSeeder(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            Microsoft.Extensions.Options.Options.Create(new DemoOptions
            {
                Sembrar = true,
                Password = claveDemo,
            }),
            TimeProvider.System,
            Microsoft.Extensions.Logging.Abstractions.NullLogger<DemoSeeder>.Instance);

        await seeder.StartAsync(CancellationToken.None);
        await seeder.StartAsync(CancellationToken.None);

        using var clienteAdmin = factory.CreateClient();
        var rAdmin = await clienteAdmin.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("admindemo@gmail.com", claveDemo));
        Assert.Equal(HttpStatusCode.OK, rAdmin.StatusCode);
        var authAdmin = await rAdmin.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal(Roles.Administrador, authAdmin!.Usuario.Rol);

        using var clienteDemo = factory.CreateClient();
        var rLogin = await clienteDemo.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("reclutadordemo@gmail.com", claveDemo));
        Assert.Equal(HttpStatusCode.OK, rLogin.StatusCode);
        var auth = await rLogin.Content.ReadFromJsonAsync<AuthResponse>();
        clienteDemo.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", auth!.Token);

        var puestos = await clienteDemo.GetFromJsonAsync<PaginadoDto<PuestoDto>>("/api/puestos?page=1&pageSize=20");
        var candidatos = await clienteDemo.GetFromJsonAsync<PaginadoDto<CandidatoDto>>("/api/candidatos?page=1&pageSize=20");
        var postulaciones = await clienteDemo.GetFromJsonAsync<PaginadoDto<PostulacionDto>>("/api/postulaciones?page=1&pageSize=20");
        var evaluaciones = await clienteDemo.GetFromJsonAsync<IReadOnlyList<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        var reuniones = await clienteDemo.GetFromJsonAsync<IReadOnlyList<ReunionDto>>("/api/reuniones");

        Assert.Equal(2, puestos!.Items.Count);
        var analista = Assert.Single(puestos.Items, p => p.Titulo == "Analista de Operaciones (demo)");
        var perfilAnalista = await clienteDemo.GetFromJsonAsync<IReadOnlyList<PuestoDimensionDto>>($"/api/puestos/{analista.Id}/perfil");
        Assert.Equal(3, perfilAnalista!.Count);
        Assert.All(perfilAnalista, d => Assert.True(d.ValorMin >= 40m && d.ValorMax <= 90m));

        Assert.Equal(6, candidatos!.Items.Count);
        Assert.Equal(6, postulaciones!.Items.Count);
        Assert.Equal(6, evaluaciones!.Count);
        Assert.NotEmpty(reuniones!);
        Assert.DoesNotContain(candidatos.Items, c => c.Email is "diegodemo@gmail.com" or "brunodemo@gmail.com");

        // Reclutador independiente sin empresa asignada
        using var clienteIndep = factory.CreateClient();
        var rIndep = await clienteIndep.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("independientedemo@gmail.com", claveDemo));
        Assert.Equal(HttpStatusCode.OK, rIndep.StatusCode);
        var authIndep = await rIndep.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Null(authIndep!.Usuario.EmpresaId);
        clienteIndep.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authIndep.Token);

        var candsIndep = await clienteIndep.GetFromJsonAsync<PaginadoDto<CandidatoDto>>("/api/candidatos?page=1&pageSize=20");
        var postsIndep = await clienteIndep.GetFromJsonAsync<PaginadoDto<PostulacionDto>>("/api/postulaciones?page=1&pageSize=20");
        Assert.Single(candsIndep!.Items, c => c.Email == "brunodemo@gmail.com");
        Assert.Single(postsIndep!.Items, p => p.PuestoTitulo == "Puesto general");

        // Aislamiento entre empresas: Norte Logística solo ve sus propios procesos
        using var clienteNorte = factory.CreateClient();
        var rNorte = await clienteNorte.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("luciademo@gmail.com", claveDemo));
        Assert.Equal(HttpStatusCode.OK, rNorte.StatusCode);
        var authNorte = await rNorte.Content.ReadFromJsonAsync<AuthResponse>();
        clienteNorte.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authNorte!.Token);

        var candsNorte = await clienteNorte.GetFromJsonAsync<PaginadoDto<CandidatoDto>>("/api/candidatos?page=1&pageSize=20");
        Assert.Single(candsNorte!.Items, c => c.Email == "diegodemo@gmail.com");

        // Empresa Demo y Candidata Camila también pueden ingresar con Hola1234
        using var clienteEmpresa = factory.CreateClient();
        var rEmpLogin = await clienteEmpresa.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("empresademo@gmail.com", claveDemo));
        Assert.Equal(HttpStatusCode.OK, rEmpLogin.StatusCode);

        using var clienteCand = factory.CreateClient();
        var rCandLogin = await clienteCand.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("camilademo@gmail.com", claveDemo));
        Assert.Equal(HttpStatusCode.OK, rCandLogin.StatusCode);
    }

    [Fact]
    public async Task Listar_empresas_y_candidatos_filtran_por_parametro_q()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var cuit = CuitUnico();
        var rEmp = await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest("Buscable Alpha S.A.", cuit));
        Assert.Equal(HttpStatusCode.Created, rEmp.StatusCode);
        var emp = await rEmp.Content.ReadFromJsonAsync<EmpresaDto>();

        var rPuesto = await admin.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(emp!.Id, "Puesto Buscable", "Desc"));
        Assert.Equal(HttpStatusCode.Created, rPuesto.StatusCode);
        var puesto = await rPuesto.Content.ReadFromJsonAsync<PuestoDto>();

        var emailCand = $"buscable.{Guid.NewGuid():N}@ejemplo.test";
        var rCand = await admin.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest("Zoe", "Buscable", emailCand, PuestoId: puesto!.Id));
        Assert.Equal(HttpStatusCode.Created, rCand.StatusCode);

        var empsFiltradas = await admin.GetFromJsonAsync<PaginadoDto<EmpresaDto>>("/api/empresas?page=1&pageSize=20&q=Alpha");
        Assert.Contains(empsFiltradas!.Items, e => e.Id == emp.Id);
        var empsSinMatch = await admin.GetFromJsonAsync<PaginadoDto<EmpresaDto>>("/api/empresas?page=1&pageSize=20&q=Inexistente9999");
        Assert.DoesNotContain(empsSinMatch!.Items, e => e.Id == emp.Id);

        var candsFiltrados = await admin.GetFromJsonAsync<PaginadoDto<CandidatoDto>>($"/api/candidatos?page=1&pageSize=20&q={Uri.EscapeDataString("Zoe")}");
        Assert.Contains(candsFiltrados!.Items, c => c.Email == emailCand);
    }

    [Fact]
    public async Task Reclutador_independiente_puede_vincularse_a_empresa_conservando_sus_candidatos()
    {
        using var anon = factory.CreateClient();
        var emailRec = $"indep-{Guid.NewGuid():N}@ejemplo.test";
        var passRec = "ClaveSegura123";
        var regResp = await anon.PostAsJsonAsync("/api/auth/registro", new RegistroRequest(
            "Elena", "Vega", emailRec, passRec, AceptaTerminos: true, Rol: Roles.Reclutador));
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);
        var authIndep = (await regResp.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.Null(authIndep.Usuario.EmpresaId);
        Assert.Null(authIndep.Usuario.ReclutadorId);

        using var clienteIndep = factory.CreateClient();
        clienteIndep.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authIndep.Token);

        var emailCandPrevio = $"cand-indep-{Guid.NewGuid():N}@ejemplo.test";
        var rCandPrev = await clienteIndep.PostAsJsonAsync("/api/candidatos", new CrearCandidatoRequest(
            "Bruno", "Peralta", emailCandPrevio, PuestoId: null));
        Assert.Equal(HttpStatusCode.Created, rCandPrev.StatusCode);

        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var indeps = await admin.GetFromJsonAsync<PaginadoDto<ReclutadorIndependienteDto>>(
            $"/api/reclutadores/independientes?page=1&pageSize=20&q={Uri.EscapeDataString("Vega")}");
        var itemIndep = Assert.Single(indeps!.Items, i => i.UsuarioId == authIndep.Usuario.Id);
        Assert.Equal("Elena", itemIndep.Nombre);
        Assert.Equal("Vega", itemIndep.Apellido);
        Assert.Equal(emailRec, itemIndep.Email);

        // Empresa inactiva rechaza vinculacion
        var rEmpInactiva = await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest("Empresa Inactiva SRL", CuitUnico()));
        var empInactiva = (await rEmpInactiva.Content.ReadFromJsonAsync<EmpresaDto>())!;
        await admin.PatchAsJsonAsync($"/api/empresas/{empInactiva.Id}/estado", new CambiarEstadoEmpresaRequest(false));
        var rVincInactiva = await admin.PostAsJsonAsync("/api/reclutadores/vincular",
            new VincularReclutadorRequest(authIndep.Usuario.Id, empInactiva.Id));
        Assert.Equal(HttpStatusCode.BadRequest, rVincInactiva.StatusCode);

        // Empresa activa recibe al reclutador
        var rEmp = await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest("Empresa Vinculante S.A.", CuitUnico()));
        Assert.Equal(HttpStatusCode.Created, rEmp.StatusCode);
        var emp = (await rEmp.Content.ReadFromJsonAsync<EmpresaDto>())!;

        var rPuesto = await admin.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(emp.Id, "Puesto Empresa", "Desc"));
        Assert.Equal(HttpStatusCode.Created, rPuesto.StatusCode);

        var rVinc = await admin.PostAsJsonAsync("/api/reclutadores/vincular",
            new VincularReclutadorRequest(authIndep.Usuario.Id, emp.Id));
        Assert.Equal(HttpStatusCode.Created, rVinc.StatusCode);
        var vinculado = (await rVinc.Content.ReadFromJsonAsync<ReclutadorDto>())!;
        Assert.Equal(emp.Id, vinculado.EmpresaId);
        Assert.Equal("Empresa Vinculante S.A.", vinculado.EmpresaRazonSocial);
        Assert.Equal("Elena", vinculado.Nombre);
        Assert.Equal("Vega", vinculado.Apellido);
        Assert.Equal(emailRec, vinculado.Email);

        // Ya no figura en pendientes ni permite doble vinculacion
        var indepsDespues = await admin.GetFromJsonAsync<PaginadoDto<ReclutadorIndependienteDto>>(
            $"/api/reclutadores/independientes?page=1&pageSize=20&q={Uri.EscapeDataString(emailRec)}");
        Assert.Empty(indepsDespues!.Items);

        var rReintento = await admin.PostAsJsonAsync("/api/reclutadores/vincular",
            new VincularReclutadorRequest(authIndep.Usuario.Id, emp.Id));
        Assert.Equal(HttpStatusCode.BadRequest, rReintento.StatusCode);

        // Al iniciar sesion nuevamente conserva su candidato previo y accede a los puestos de la empresa
        var rLogin = await anon.PostAsJsonAsync("/api/auth/login", new LoginRequest(emailRec, passRec));
        Assert.Equal(HttpStatusCode.OK, rLogin.StatusCode);
        var authVinculado = (await rLogin.Content.ReadFromJsonAsync<AuthResponse>())!;
        Assert.Equal(emp.Id, authVinculado.Usuario.EmpresaId);
        Assert.Equal(vinculado.Id, authVinculado.Usuario.ReclutadorId);

        using var clienteVinculado = factory.CreateClient();
        clienteVinculado.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authVinculado.Token);

        var candsVisibles = await clienteVinculado.GetFromJsonAsync<PaginadoDto<CandidatoDto>>("/api/candidatos?page=1&pageSize=20");
        Assert.Contains(candsVisibles!.Items, c => c.Email == emailCandPrevio);

        var puestosEmpresa = await clienteVinculado.GetFromJsonAsync<PaginadoDto<PuestoDto>>("/api/puestos?page=1&pageSize=20");
        Assert.Contains(puestosEmpresa!.Items, p => p.Titulo == "Puesto Empresa");

        var tablero = await clienteVinculado.GetFromJsonAsync<PaginadoDto<FilaTableroDto>>("/api/tablero?page=1&pageSize=20");
        Assert.Contains(tablero!.Items, f => f.CandidatoEmail == emailCandPrevio);
    }
}
