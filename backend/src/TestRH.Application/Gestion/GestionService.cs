using System.ComponentModel.DataAnnotations;
using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.IA;
using TestRH.Application.Persistencia;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Auditoria;
using TestRH.Domain.Gestion;

namespace TestRH.Application.Gestion;

/// <summary>
/// Servicios de aplicación para ABMC de empresas, reclutadores, puestos, perfiles requeridos y candidatos
/// con aislamiento entre empresas (GES-02, GES-03, RF-02, RF-06, RNF-01, C-2, C-3).
/// </summary>
public sealed class GestionService(
    IGestionRepositorio repo,
    IIdentidadService identidad,
    ICurrentUser currentUser,
    IAuditoriaRegistro auditoria,
    ICatalogoInstrumentos catalogoInstrumentos,
    IUnidadDeTrabajo uow,
    TimeProvider reloj,
    ITokenService? tokenService = null) : IPerfilRequeridoLectura, IPostulacionLectura, ICandidatoDelUsuarioLectura
{
    // ---------- Empresas (solo Administrador) ----------

    public Task<PaginadoDto<EmpresaDto>> ListarEmpresasAsync(
        int page = 1,
        int pageSize = 10,
        bool incluirInactivas = false,
        string? q = null,
        CancellationToken ct = default)
    {
        var (p, ps) = NormalizarPaginacion(page, pageSize);
        return repo.ListarEmpresasAsync(p, ps, incluirInactivas, q, ct);
    }

    public async Task<EmpresaDto?> ObtenerEmpresaAsync(Guid id, CancellationToken ct = default)
    {
        var emp = await repo.ObtenerEmpresaAsync(id, ct);
        return emp is null ? null : AEmpresaDto(emp);
    }

    public async Task<ResultadoGestion<EmpresaDto>> CrearEmpresaAsync(GuardarEmpresaRequest req, CancellationToken ct = default)
    {
        var errores = ValidarCamposEmpresa(req.RazonSocial, req.Cuit, out var cuitNormalizado);
        if (errores.Count > 0) return ResultadoGestion<EmpresaDto>.FalloMultiple(errores);

        if (await repo.ExisteCuitEmpresaAsync(cuitNormalizado!, null, ct))
            return ResultadoGestion<EmpresaDto>.Fallo("cuit", "Ya existe una empresa con ese CUIT.");

        var ahora = reloj.GetUtcNow().UtcDateTime;
        Guid? usuarioEmpresaId = null;

        if (!string.IsNullOrWhiteSpace(req.EmailCuenta))
        {
            if (string.IsNullOrWhiteSpace(req.PasswordCuenta))
                return ResultadoGestion<EmpresaDto>.Fallo("passwordCuenta", "La contraseña de la cuenta de empresa es obligatoria.");

            var creada = await identidad.CrearCuentaConRolAsync(req.EmailCuenta.Trim(), req.PasswordCuenta, Roles.Empresa, ct);
            if (creada.Usuario is null)
                return ResultadoGestion<EmpresaDto>.Fallo("emailCuenta", creada.Errores.FirstOrDefault() ?? "No se pudo crear la cuenta de la empresa.");

            usuarioEmpresaId = creada.Usuario.Id;
        }

        var empresa = Empresa.Crear(req.RazonSocial, cuitNormalizado!, ahora, usuarioEmpresaId);
        await repo.AgregarEmpresaAsync(empresa, ct);
        await repo.GuardarCambiosAsync(ct);

        return ResultadoGestion<EmpresaDto>.Ok(AEmpresaDto(empresa));
    }

    public async Task<ResultadoGestion<EmpresaDto>> EditarEmpresaAsync(Guid id, GuardarEmpresaRequest req, CancellationToken ct = default)
    {
        var empresa = await repo.ObtenerEmpresaAsync(id, ct);
        if (empresa is null) return ResultadoGestion<EmpresaDto>.RecursoNoEncontrado();

        var errores = ValidarCamposEmpresa(req.RazonSocial, req.Cuit, out var cuitNormalizado);
        if (errores.Count > 0) return ResultadoGestion<EmpresaDto>.FalloMultiple(errores);

        if (await repo.ExisteCuitEmpresaAsync(cuitNormalizado!, id, ct))
            return ResultadoGestion<EmpresaDto>.Fallo("cuit", "Ya existe una empresa con ese CUIT.");

        empresa.Actualizar(req.RazonSocial, cuitNormalizado!);
        await repo.GuardarCambiosAsync(ct);

        return ResultadoGestion<EmpresaDto>.Ok(AEmpresaDto(empresa));
    }

    public async Task<ResultadoGestion<EmpresaDto>> CambiarEstadoEmpresaAsync(Guid id, bool activa, CancellationToken ct = default)
    {
        var empresa = await repo.ObtenerEmpresaAsync(id, ct);
        if (empresa is null) return ResultadoGestion<EmpresaDto>.RecursoNoEncontrado();

        empresa.CambiarEstado(activa);
        await repo.GuardarCambiosAsync(ct);

        return ResultadoGestion<EmpresaDto>.Ok(AEmpresaDto(empresa));
    }

    // ---------- Reclutadores (Administrador o Empresa) ----------

    public async Task<PaginadoDto<ReclutadorDto>> ListarReclutadoresAsync(
        int page = 1,
        int pageSize = 10,
        bool incluirInactivos = false,
        string? q = null,
        CancellationToken ct = default)
    {
        var (p, ps) = NormalizarPaginacion(page, pageSize);
        Guid? filtroEmpresa = currentUser.Rol == Roles.Administrador ? null : currentUser.EmpresaId;
        if (currentUser.Rol != Roles.Administrador && filtroEmpresa is null)
            return new PaginadoDto<ReclutadorDto>([], 0, p, ps);

        return await repo.ListarReclutadoresAsync(filtroEmpresa, p, ps, incluirInactivos, q, ct);
    }

    public async Task<ResultadoGestion<ReclutadorDto>> ObtenerReclutadorAsync(Guid id, CancellationToken ct = default)
    {
        var rec = await repo.ObtenerReclutadorAsync(id, ct);
        if (rec is null || !PuedeAccederAEmpresa(rec.EmpresaId))
            return ResultadoGestion<ReclutadorDto>.RecursoNoEncontrado();

        var dto = await repo.ObtenerReclutadorDtoAsync(id, ct);
        return dto is null
            ? ResultadoGestion<ReclutadorDto>.RecursoNoEncontrado()
            : ResultadoGestion<ReclutadorDto>.Ok(dto);
    }

    public async Task<ResultadoGestion<ReclutadorDto>> CrearReclutadorAsync(CrearReclutadorRequest req, CancellationToken ct = default)
    {
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(req.Nombre)) errores["nombre"] = ["El nombre es obligatorio."];
        if (string.IsNullOrWhiteSpace(req.Apellido)) errores["apellido"] = ["El apellido es obligatorio."];
        if (string.IsNullOrWhiteSpace(req.Email) || !req.Email.Contains('@')) errores["email"] = ["El correo no es válido."];
        if (string.IsNullOrWhiteSpace(req.Password)) errores["password"] = ["La contraseña es obligatoria."];
        if (!string.IsNullOrWhiteSpace(req.RolEnEmpresa) && !RolesEnEmpresa.EsValido(req.RolEnEmpresa))
            errores["rolEnEmpresa"] = ["El rol en la empresa no es válido."];
        if (errores.Count > 0) return ResultadoGestion<ReclutadorDto>.FalloMultiple(errores);

        var rolEnEmpresa = RolesEnEmpresa.Normalizar(req.RolEnEmpresa);
        if (rolEnEmpresa != RolesEnEmpresa.Reclutador && !PuedeAdministrarRolesEquipo())
            return ResultadoGestion<ReclutadorDto>.AccesoProhibido();

        var (empresa, falloEmpresa) = await ResolverEmpresaActivaAsync<ReclutadorDto>(
            req.EmpresaId,
            "No se pueden dar de alta reclutadores en una empresa inactiva.",
            ct);
        if (empresa is null) return falloEmpresa!;

        var creado = await identidad.CrearCuentaConRolAsync(req.Email.Trim(), req.Password, Roles.Reclutador, ct);
        if (creado.Usuario is null)
            return ResultadoGestion<ReclutadorDto>.Fallo("email", creado.Errores.FirstOrDefault() ?? "No se pudo crear el usuario.");

        var reclutador = Reclutador.Crear(creado.Usuario.Id, empresa.Id, req.Nombre, req.Apellido, rolEnEmpresa: rolEnEmpresa);
        await repo.AgregarReclutadorAsync(reclutador, ct);
        await repo.GuardarCambiosAsync(ct);

        return ResultadoGestion<ReclutadorDto>.Ok(new ReclutadorDto(
            reclutador.Id,
            empresa.Id,
            empresa.RazonSocial,
            reclutador.Nombre,
            reclutador.Apellido,
            creado.Usuario.Email,
            reclutador.Activo,
            reclutador.RolEnEmpresa));
    }

    public async Task<ResultadoGestion<ReclutadorDto>> EditarReclutadorAsync(Guid id, EditarReclutadorRequest req, CancellationToken ct = default)
    {
        var rec = await repo.ObtenerReclutadorAsync(id, ct);
        if (rec is null || !PuedeAccederAEmpresa(rec.EmpresaId))
            return ResultadoGestion<ReclutadorDto>.RecursoNoEncontrado();

        if (!PuedeModificarMiembro(rec))
            return ResultadoGestion<ReclutadorDto>.AccesoProhibido();

        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(req.Nombre)) errores["nombre"] = ["El nombre es obligatorio."];
        if (string.IsNullOrWhiteSpace(req.Apellido)) errores["apellido"] = ["El apellido es obligatorio."];
        if (!string.IsNullOrWhiteSpace(req.RolEnEmpresa) && !RolesEnEmpresa.EsValido(req.RolEnEmpresa))
            errores["rolEnEmpresa"] = ["El rol en la empresa no es válido."];
        if (errores.Count > 0) return ResultadoGestion<ReclutadorDto>.FalloMultiple(errores);

        if (!string.IsNullOrWhiteSpace(req.RolEnEmpresa))
        {
            var nuevoRol = RolesEnEmpresa.Normalizar(req.RolEnEmpresa);
            if (!string.Equals(nuevoRol, rec.RolEnEmpresa, StringComparison.OrdinalIgnoreCase))
            {
                if (!PuedeAdministrarRolesEquipo())
                    return ResultadoGestion<ReclutadorDto>.AccesoProhibido();
                if (rec.Activo
                    && RolesEnEmpresa.EsDueno(rec.RolEnEmpresa)
                    && !RolesEnEmpresa.EsDueno(nuevoRol)
                    && currentUser.Rol != Roles.Administrador)
                {
                    var otrosDuenos = await repo.ContarDuenosActivosEmpresaAsync(rec.EmpresaId, rec.Id, ct);
                    if (otrosDuenos == 0)
                        return ResultadoGestion<ReclutadorDto>.Fallo("rolEnEmpresa", "La empresa debe conservar al menos un Dueño activo.");
                }
                rec.CambiarRolEnEmpresa(nuevoRol);
            }
        }

        rec.Actualizar(req.Nombre, req.Apellido);
        await repo.GuardarCambiosAsync(ct);

        var dto = await repo.ObtenerReclutadorDtoAsync(id, ct);
        return ResultadoGestion<ReclutadorDto>.Ok(dto!);
    }

    public async Task<ResultadoGestion<ReclutadorDto>> CambiarEstadoReclutadorAsync(Guid id, bool activo, CancellationToken ct = default)
    {
        var rec = await repo.ObtenerReclutadorAsync(id, ct);
        if (rec is null || !PuedeAccederAEmpresa(rec.EmpresaId))
            return ResultadoGestion<ReclutadorDto>.RecursoNoEncontrado();

        if (!PuedeModificarMiembro(rec))
            return ResultadoGestion<ReclutadorDto>.AccesoProhibido();

        if (!activo && rec.Activo && RolesEnEmpresa.EsDueno(rec.RolEnEmpresa) && currentUser.Rol != Roles.Administrador)
        {
            var otrosDuenos = await repo.ContarDuenosActivosEmpresaAsync(rec.EmpresaId, rec.Id, ct);
            if (otrosDuenos == 0)
                return ResultadoGestion<ReclutadorDto>.Fallo("activo", "La empresa debe conservar al menos un Dueño activo.");
        }

        rec.CambiarEstado(activo);
        await repo.GuardarCambiosAsync(ct);

        var dto = await repo.ObtenerReclutadorDtoAsync(id, ct);
        return ResultadoGestion<ReclutadorDto>.Ok(dto!);
    }

    public async Task<ResultadoGestion<ReclutadorDto>> CambiarRolReclutadorAsync(Guid id, string rolEnEmpresa, CancellationToken ct = default)
    {
        if (!PuedeAdministrarRolesEquipo())
            return ResultadoGestion<ReclutadorDto>.AccesoProhibido();

        if (!RolesEnEmpresa.EsValido(rolEnEmpresa))
            return ResultadoGestion<ReclutadorDto>.Fallo("rolEnEmpresa", "El rol en la empresa debe ser Dueno, Coordinador o Reclutador.");

        var rec = await repo.ObtenerReclutadorAsync(id, ct);
        if (rec is null || !PuedeAccederAEmpresa(rec.EmpresaId))
            return ResultadoGestion<ReclutadorDto>.RecursoNoEncontrado();

        var rolNormalizado = RolesEnEmpresa.Normalizar(rolEnEmpresa);
        if (rec.Activo
            && RolesEnEmpresa.EsDueno(rec.RolEnEmpresa)
            && !RolesEnEmpresa.EsDueno(rolNormalizado)
            && currentUser.Rol != Roles.Administrador)
        {
            var otrosDuenos = await repo.ContarDuenosActivosEmpresaAsync(rec.EmpresaId, rec.Id, ct);
            if (otrosDuenos == 0)
                return ResultadoGestion<ReclutadorDto>.Fallo("rolEnEmpresa", "La empresa debe conservar al menos un Dueño activo.");
        }

        rec.CambiarRolEnEmpresa(rolNormalizado);
        await repo.GuardarCambiosAsync(ct);
        await auditoria.RegistrarAsync(
            AccionesAuditoria.Modificacion,
            nameof(Reclutador),
            rec.Id,
            $"Operacion=CambioRolEnEmpresa Rol={rec.RolEnEmpresa}",
            ct);

        var dto = await repo.ObtenerReclutadorDtoAsync(id, ct);
        return ResultadoGestion<ReclutadorDto>.Ok(dto!);
    }

    private bool PuedeAdministrarRolesEquipo() =>
        currentUser.Rol == Roles.Administrador
        || currentUser.Rol == Roles.Empresa
        || (currentUser.Rol == Roles.Reclutador && RolesEnEmpresa.EsDueno(currentUser.RolEnEmpresa));

    private bool PuedeModificarMiembro(Reclutador objetivo)
    {
        if (currentUser.Rol == Roles.Administrador || currentUser.Rol == Roles.Empresa)
            return true;
        if (currentUser.Rol != Roles.Reclutador)
            return false;
        if (RolesEnEmpresa.EsDueno(currentUser.RolEnEmpresa))
            return true;
        return RolesEnEmpresa.PuedeGestionarEquipo(currentUser.RolEnEmpresa)
            && !RolesEnEmpresa.EsDueno(objetivo.RolEnEmpresa);
    }

    public Task<PaginadoDto<ReclutadorIndependienteDto>> ListarReclutadoresIndependientesAsync(
        int page = 1,
        int pageSize = 10,
        string? q = null,
        CancellationToken ct = default)
    {
        var (p, ps) = NormalizarPaginacion(page, pageSize);
        return repo.ListarReclutadoresIndependientesAsync(p, ps, q, ct);
    }

    public async Task<ResultadoGestion<ReclutadorDto>> VincularReclutadorAsync(
        VincularReclutadorRequest req,
        CancellationToken ct = default)
    {
        var errores = new Dictionary<string, string[]>();
        if (req.UsuarioId == Guid.Empty) errores["usuarioId"] = ["El reclutador a vincular es obligatorio."];
        if (req.EmpresaId == Guid.Empty) errores["empresaId"] = ["La empresa es obligatoria."];
        if (errores.Count > 0) return ResultadoGestion<ReclutadorDto>.FalloMultiple(errores);

        var empresa = await repo.ObtenerEmpresaAsync(req.EmpresaId, ct);
        if (empresa is null)
            return ResultadoGestion<ReclutadorDto>.RecursoNoEncontrado();
        if (!empresa.Activa)
            return ResultadoGestion<ReclutadorDto>.Fallo("empresaId", "No se pueden vincular reclutadores a una empresa inactiva.");

        var usuario = await repo.ObtenerUsuarioReclutadorParaVincularAsync(req.UsuarioId, ct);
        if (usuario is null)
            return ResultadoGestion<ReclutadorDto>.RecursoNoEncontrado();
        if (usuario.YaTieneReclutador)
            return ResultadoGestion<ReclutadorDto>.Fallo("usuarioId", "El reclutador ya está vinculado a una empresa.");
        if (usuario.Bloqueado)
            return ResultadoGestion<ReclutadorDto>.Fallo("usuarioId", "La cuenta del reclutador está bloqueada.");

        if (!string.IsNullOrWhiteSpace(req.RolEnEmpresa) && !RolesEnEmpresa.EsValido(req.RolEnEmpresa))
            return ResultadoGestion<ReclutadorDto>.Fallo("rolEnEmpresa", "El rol en la empresa no es válido.");

        var reclutador = Reclutador.Crear(
            usuario.UsuarioId,
            empresa.Id,
            usuario.Nombre,
            usuario.Apellido,
            rolEnEmpresa: req.RolEnEmpresa);
        await uow.EjecutarAsync(async ctUow =>
        {
            await repo.AgregarReclutadorAsync(reclutador, ctUow);
            await auditoria.RegistrarAsync(
                AccionesAuditoria.Creacion,
                nameof(Reclutador),
                reclutador.Id,
                "Operacion=VinculacionReclutadorIndependiente",
                ctUow);
        }, ct);

        return ResultadoGestion<ReclutadorDto>.Ok(new ReclutadorDto(
            reclutador.Id,
            empresa.Id,
            empresa.RazonSocial,
            reclutador.Nombre,
            reclutador.Apellido,
            usuario.Email,
            reclutador.Activo,
            reclutador.RolEnEmpresa));
    }

    // ---------- Invitaciones a reclutadores ----------

    public async Task<IReadOnlyList<InvitacionReclutadorDto>> ListarInvitacionesAsync(CancellationToken ct = default)
    {
        Guid? filtroEmpresa = currentUser.Rol == Roles.Administrador ? null : currentUser.EmpresaId;
        if (currentUser.Rol != Roles.Administrador && filtroEmpresa is null)
            return [];

        return await repo.ListarInvitacionesAsync(filtroEmpresa, reloj.GetUtcNow().UtcDateTime, ct);
    }

    public async Task<ResultadoGestion<InvitacionReclutadorDto>> CrearInvitacionAsync(
        CrearInvitacionReclutadorRequest req,
        CancellationToken ct = default)
    {
        var emailLimpio = (req.Email ?? "").Trim();
        if (string.IsNullOrWhiteSpace(emailLimpio) || !new EmailAddressAttribute().IsValid(emailLimpio))
            return ResultadoGestion<InvitacionReclutadorDto>.Fallo("email", "Ingresá un correo electrónico válido.");

        var (empresa, falloEmpresa) = await ResolverEmpresaActivaAsync<InvitacionReclutadorDto>(
            req.EmpresaId,
            "No se pueden emitir invitaciones desde una empresa inactiva.",
            ct);
        if (empresa is null) return falloEmpresa!;

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var emailNormalizado = emailLimpio.ToLowerInvariant();

        if (await repo.ExisteReclutadorConEmailAsync(emailNormalizado, ct))
            return ResultadoGestion<InvitacionReclutadorDto>.Fallo("email", "Ese correo ya corresponde a un reclutador vinculado a una empresa.");

        if (await repo.ExisteInvitacionPendienteAsync(empresa.Id, emailNormalizado, ahora, ct))
            return ResultadoGestion<InvitacionReclutadorDto>.Fallo("email", "Ya existe una invitación pendiente vigente para ese correo en esta empresa.");

        if (!string.IsNullOrWhiteSpace(req.RolEnEmpresa) && !RolesEnEmpresa.EsValido(req.RolEnEmpresa))
            return ResultadoGestion<InvitacionReclutadorDto>.Fallo("rolEnEmpresa", "El rol en la empresa no es válido.");

        var rolInv = RolesEnEmpresa.Normalizar(req.RolEnEmpresa);
        if (rolInv != RolesEnEmpresa.Reclutador && !PuedeAdministrarRolesEquipo())
            return ResultadoGestion<InvitacionReclutadorDto>.AccesoProhibido();

        var invitacion = InvitacionReclutador.Crear(
            empresa.Id,
            emailNormalizado,
            req.Nombre,
            req.Apellido,
            ahora,
            rolEnEmpresa: rolInv);
        await uow.EjecutarAsync(async ctUow =>
        {
            await repo.AgregarInvitacionAsync(invitacion, ctUow);
            await auditoria.RegistrarAsync(
                AccionesAuditoria.Creacion,
                nameof(InvitacionReclutador),
                invitacion.Id,
                "Operacion=InvitacionReclutador",
                ctUow);
        }, ct);

        return ResultadoGestion<InvitacionReclutadorDto>.Ok(AInvitacionDto(invitacion, empresa.RazonSocial, ahora));
    }

    public async Task<ResultadoGestion<InvitacionReclutadorDto>> RevocarInvitacionAsync(Guid id, CancellationToken ct = default)
    {
        var invitacion = await repo.ObtenerInvitacionAsync(id, ct);
        if (invitacion is null || !PuedeAccederAEmpresa(invitacion.EmpresaId))
            return ResultadoGestion<InvitacionReclutadorDto>.RecursoNoEncontrado();

        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (invitacion.CalcularEstadoEfectivo(ahora) != EstadosInvitacion.Pendiente)
            return ResultadoGestion<InvitacionReclutadorDto>.Fallo("estado", "Solo se pueden revocar invitaciones pendientes vigentes.");

        var empresa = await repo.ObtenerEmpresaAsync(invitacion.EmpresaId, ct);
        await uow.EjecutarAsync(async ctUow =>
        {
            invitacion.Revocar(ahora);
            await auditoria.RegistrarAsync(
                AccionesAuditoria.Modificacion,
                nameof(InvitacionReclutador),
                invitacion.Id,
                "Operacion=RevocacionInvitacion",
                ctUow);
        }, ct);

        return ResultadoGestion<InvitacionReclutadorDto>.Ok(
            AInvitacionDto(invitacion, empresa?.RazonSocial ?? "", ahora));
    }

    public async Task<IReadOnlyList<InvitacionReclutadorDto>> ListarMisInvitacionesAsync(CancellationToken ct = default)
    {
        if (currentUser.UsuarioId is not { } usuarioId || usuarioId == Guid.Empty)
            return [];
        if (currentUser.ReclutadorId is { } recId && recId != Guid.Empty)
            return [];

        var usuario = await repo.ObtenerUsuarioReclutadorParaVincularAsync(usuarioId, ct);
        if (usuario is null || usuario.YaTieneReclutador || string.IsNullOrWhiteSpace(usuario.Email))
            return [];

        return await repo.ListarInvitacionesPendientesPorEmailAsync(usuario.Email, reloj.GetUtcNow().UtcDateTime, ct);
    }

    public async Task<ResultadoGestion<AuthResponse>> AceptarInvitacionAsync(
        AceptarInvitacionRequest req,
        CancellationToken ct = default)
    {
        if (currentUser.UsuarioId is not { } usuarioId || usuarioId == Guid.Empty)
            return ResultadoGestion<AuthResponse>.AccesoProhibido();

        var codigo = InvitacionReclutador.NormalizarCodigo(req.Codigo ?? "");
        if (string.IsNullOrEmpty(codigo))
            return ResultadoGestion<AuthResponse>.Fallo("codigo", "Ingresá el código de invitación.");

        var usuario = await repo.ObtenerUsuarioReclutadorParaVincularAsync(usuarioId, ct);
        if (usuario is null)
            return ResultadoGestion<AuthResponse>.RecursoNoEncontrado();
        if (usuario.YaTieneReclutador)
            return ResultadoGestion<AuthResponse>.Fallo("codigo", "Tu cuenta ya pertenece a una empresa.");
        if (usuario.Bloqueado)
            return ResultadoGestion<AuthResponse>.Fallo("codigo", "Tu cuenta se encuentra bloqueada.");

        var invitacion = await repo.ObtenerInvitacionPorCodigoAsync(codigo, ct);
        if (invitacion is null)
            return ResultadoGestion<AuthResponse>.Fallo("codigo", "El código de invitación no existe o no es válido.");

        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (invitacion.Estado != EstadosInvitacion.Pendiente)
            return ResultadoGestion<AuthResponse>.Fallo("codigo", "La invitación ya fue utilizada, rechazada o revocada.");
        if (!invitacion.EstaVigente(ahora))
            return ResultadoGestion<AuthResponse>.Fallo("codigo", "La invitación venció.");
        if (!invitacion.CorrespondeACorreo(usuario.Email))
            return ResultadoGestion<AuthResponse>.Fallo("codigo", "Esta invitación fue emitida para otro correo electrónico.");

        var empresa = await repo.ObtenerEmpresaAsync(invitacion.EmpresaId, ct);
        if (empresa is null || !empresa.Activa)
            return ResultadoGestion<AuthResponse>.Fallo("codigo", "La empresa que emitió la invitación no se encuentra activa.");

        var nombreFinal = usuario.Nombre == usuario.Email && !string.IsNullOrWhiteSpace(invitacion.NombreSugerido)
            ? invitacion.NombreSugerido
            : usuario.Nombre;
        var apellidoFinal = usuario.Apellido == "Independiente" && !string.IsNullOrWhiteSpace(invitacion.ApellidoSugerido)
            ? invitacion.ApellidoSugerido
            : usuario.Apellido;

        var reclutador = Reclutador.Crear(
            usuario.UsuarioId,
            empresa.Id,
            nombreFinal,
            apellidoFinal,
            rolEnEmpresa: invitacion.RolEnEmpresa);
        await uow.EjecutarAsync(async ctUow =>
        {
            await repo.AgregarReclutadorAsync(reclutador, ctUow);
            invitacion.Aceptar(reclutador.Id, ahora);
            await auditoria.RegistrarAsync(
                AccionesAuditoria.Creacion,
                nameof(Reclutador),
                reclutador.Id,
                "Operacion=VinculacionPorInvitacion",
                ctUow);
        }, ct);

        var usuarioActualizado = new UsuarioDto(
            usuario.UsuarioId,
            usuario.Email,
            Roles.Reclutador,
            reclutador.Nombre,
            EmpresaId: empresa.Id,
            ReclutadorId: reclutador.Id,
            RolEnEmpresa: reclutador.RolEnEmpresa);

        if (tokenService is null)
            throw new InvalidOperationException("ITokenService es obligatorio para emitir la nueva sesión del reclutador.");

        var token = tokenService.Emitir(usuarioActualizado);
        return ResultadoGestion<AuthResponse>.Ok(new AuthResponse(token.Token, token.ExpiraEn, usuarioActualizado));
    }

    public async Task<ResultadoGestion<InvitacionReclutadorDto>> RechazarInvitacionAsync(Guid id, CancellationToken ct = default)
    {
        if (currentUser.UsuarioId is not { } usuarioId || usuarioId == Guid.Empty)
            return ResultadoGestion<InvitacionReclutadorDto>.AccesoProhibido();

        var usuario = await repo.ObtenerUsuarioReclutadorParaVincularAsync(usuarioId, ct);
        if (usuario is null)
            return ResultadoGestion<InvitacionReclutadorDto>.RecursoNoEncontrado();

        var invitacion = await repo.ObtenerInvitacionAsync(id, ct);
        if (invitacion is null || !invitacion.CorrespondeACorreo(usuario.Email))
            return ResultadoGestion<InvitacionReclutadorDto>.RecursoNoEncontrado();

        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (invitacion.CalcularEstadoEfectivo(ahora) != EstadosInvitacion.Pendiente)
            return ResultadoGestion<InvitacionReclutadorDto>.Fallo("estado", "Solo se pueden rechazar invitaciones pendientes vigentes.");

        var empresa = await repo.ObtenerEmpresaAsync(invitacion.EmpresaId, ct);
        await uow.EjecutarAsync(async ctUow =>
        {
            invitacion.Rechazar(ahora);
            await auditoria.RegistrarAsync(
                AccionesAuditoria.Modificacion,
                nameof(InvitacionReclutador),
                invitacion.Id,
                "Operacion=RechazoInvitacion",
                ctUow);
        }, ct);

        return ResultadoGestion<InvitacionReclutadorDto>.Ok(
            AInvitacionDto(invitacion, empresa?.RazonSocial ?? "", ahora));
    }

    // ---------- Puestos y Perfil Requerido (GES-03, C-2, C-3) ----------

    public async Task<PaginadoDto<PuestoDto>> ListarPuestosAsync(
        int page = 1,
        int pageSize = 10,
        bool incluirInactivos = false,
        string? q = null,
        CancellationToken ct = default)
    {
        var (p, ps) = NormalizarPaginacion(page, pageSize);
        Guid? filtroEmpresa = currentUser.Rol == Roles.Administrador ? null : currentUser.EmpresaId;
        if (currentUser.Rol != Roles.Administrador && filtroEmpresa is null)
            return new PaginadoDto<PuestoDto>([], 0, p, ps);

        return await repo.ListarPuestosAsync(filtroEmpresa, p, ps, incluirInactivos, q, ct);
    }

    public async Task<ResultadoGestion<PuestoDto>> ObtenerPuestoAsync(Guid id, CancellationToken ct = default)
    {
        var puesto = await repo.ObtenerPuestoConPerfilAsync(id, ct);
        if (puesto is null || !PuedeAccederAEmpresa(puesto.EmpresaId))
            return ResultadoGestion<PuestoDto>.RecursoNoEncontrado();

        var dto = await repo.ObtenerPuestoDtoAsync(id, ct);
        return dto is null
            ? ResultadoGestion<PuestoDto>.RecursoNoEncontrado()
            : ResultadoGestion<PuestoDto>.Ok(dto);
    }

    public async Task<ResultadoGestion<PuestoDto>> CrearPuestoAsync(CrearPuestoRequest req, CancellationToken ct = default)
    {
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(req.Titulo)) errores["titulo"] = ["El título del puesto es obligatorio."];
        if (string.IsNullOrWhiteSpace(req.Descripcion)) errores["descripcion"] = ["La descripción del puesto es obligatoria."];
        if (errores.Count > 0) return ResultadoGestion<PuestoDto>.FalloMultiple(errores);

        var empresaId = currentUser.Rol == Roles.Administrador ? req.EmpresaId : currentUser.EmpresaId;
        if (empresaId is null || empresaId == Guid.Empty)
            return ResultadoGestion<PuestoDto>.Fallo("empresaId", "La empresa es obligatoria.");

        var empresa = await repo.ObtenerEmpresaAsync(empresaId.Value, ct);
        if (empresa is null || !PuedeAccederAEmpresa(empresa.Id))
            return ResultadoGestion<PuestoDto>.RecursoNoEncontrado();
        if (!empresa.Activa)
            return ResultadoGestion<PuestoDto>.Fallo("empresaId", "No se pueden publicar puestos en una empresa inactiva.");

        var puesto = Puesto.Crear(empresa.Id, req.Titulo, req.Descripcion);
        await repo.AgregarPuestoAsync(puesto, ct);
        await repo.GuardarCambiosAsync(ct);

        return ResultadoGestion<PuestoDto>.Ok(new PuestoDto(
            puesto.Id,
            empresa.Id,
            empresa.RazonSocial,
            puesto.Titulo,
            puesto.Descripcion,
            puesto.Activo,
            0));
    }

    public async Task<ResultadoGestion<PuestoDto>> EditarPuestoAsync(Guid id, EditarPuestoRequest req, CancellationToken ct = default)
    {
        var puesto = await repo.ObtenerPuestoConPerfilAsync(id, ct);
        if (puesto is null || !PuedeAccederAEmpresa(puesto.EmpresaId))
            return ResultadoGestion<PuestoDto>.RecursoNoEncontrado();

        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(req.Titulo)) errores["titulo"] = ["El título del puesto es obligatorio."];
        if (string.IsNullOrWhiteSpace(req.Descripcion)) errores["descripcion"] = ["La descripción del puesto es obligatoria."];
        if (errores.Count > 0) return ResultadoGestion<PuestoDto>.FalloMultiple(errores);

        puesto.Actualizar(req.Titulo, req.Descripcion);
        await repo.GuardarCambiosAsync(ct);

        var dto = await repo.ObtenerPuestoDtoAsync(id, ct);
        return ResultadoGestion<PuestoDto>.Ok(dto!);
    }

    public async Task<ResultadoGestion<PuestoDto>> CambiarEstadoPuestoAsync(Guid id, bool activo, CancellationToken ct = default)
    {
        var puesto = await repo.ObtenerPuestoConPerfilAsync(id, ct);
        if (puesto is null || !PuedeAccederAEmpresa(puesto.EmpresaId))
            return ResultadoGestion<PuestoDto>.RecursoNoEncontrado();

        puesto.CambiarEstado(activo);
        await repo.GuardarCambiosAsync(ct);

        var dto = await repo.ObtenerPuestoDtoAsync(id, ct);
        return ResultadoGestion<PuestoDto>.Ok(dto!);
    }

    public async Task<ResultadoGestion<bool>> EliminarPuestoAsync(Guid id, CancellationToken ct = default)
    {
        var puesto = await repo.ObtenerPuestoConPerfilAsync(id, ct);
        if (puesto is null || !PuedeAccederAEmpresa(puesto.EmpresaId))
            return ResultadoGestion<bool>.RecursoNoEncontrado();

        if (await repo.PuestoTienePostulacionesAsync(id, ct))
            return ResultadoGestion<bool>.Fallo(
                "puestoId",
                "El puesto tiene postulaciones asociadas; solo se permite su baja lógica (Activo = false).");

        await repo.EliminarPuestoAsync(puesto, ct);
        await repo.GuardarCambiosAsync(ct);

        return ResultadoGestion<bool>.Ok(true);
    }

    public async Task<ResultadoGestion<IReadOnlyList<PuestoDimensionDto>>> ObtenerPerfilPuestoAsync(Guid puestoId, CancellationToken ct = default)
    {
        var puesto = await repo.ObtenerPuestoConPerfilAsync(puestoId, ct);
        if (puesto is null || !PuedeAccederAEmpresa(puesto.EmpresaId))
            return ResultadoGestion<IReadOnlyList<PuestoDimensionDto>>.RecursoNoEncontrado();

        var perfil = await repo.ObtenerPerfilPuestoAsync(puestoId, ct);
        return ResultadoGestion<IReadOnlyList<PuestoDimensionDto>>.Ok(perfil);
    }

    public async Task<ResultadoGestion<IReadOnlyList<PuestoDimensionDto>>> GuardarPerfilPuestoAsync(
        Guid puestoId,
        IReadOnlyList<PuestoDimensionDto>? dimensiones,
        CancellationToken ct = default)
    {
        var puesto = await repo.ObtenerPuestoConPerfilAsync(puestoId, ct);
        if (puesto is null || !PuedeAccederAEmpresa(puesto.EmpresaId))
            return ResultadoGestion<IReadOnlyList<PuestoDimensionDto>>.RecursoNoEncontrado();

        var lista = dimensiones ?? [];
        var errores = new List<string>();
        var claves = new HashSet<(string, string)>();
        var tuplas = new List<(string InstrumentoCodigo, string DimensionCodigo, decimal ValorMin, decimal ValorMax)>();

        foreach (var d in lista)
        {
            var instCod = d.InstrumentoCodigo?.Trim().ToUpperInvariant() ?? "";
            var dimCod = d.DimensionCodigo?.Trim().ToUpperInvariant() ?? "";

            if (string.IsNullOrWhiteSpace(instCod) || string.IsNullOrWhiteSpace(dimCod))
            {
                errores.Add("El código de instrumento y el código de dimensión son obligatorios.");
                continue;
            }

            if (d.ValorMin > d.ValorMax)
            {
                errores.Add($"En la dimensión '{dimCod}' ({instCod}), el valor mínimo ({d.ValorMin}) supera al máximo ({d.ValorMax}).");
                continue;
            }

            if (!claves.Add((instCod, dimCod)))
            {
                errores.Add($"La dimensión '{dimCod}' del instrumento '{instCod}' está repetida en el perfil.");
                continue;
            }

            if (!await catalogoInstrumentos.ExisteDimensionVigenteAsync(instCod, dimCod, ct))
            {
                errores.Add($"La dimensión '{dimCod}' del instrumento '{instCod}' no existe en ningún instrumento activo del catálogo.");
                continue;
            }

            tuplas.Add((instCod, dimCod, d.ValorMin, d.ValorMax));
        }

        if (errores.Count > 0)
            return ResultadoGestion<IReadOnlyList<PuestoDimensionDto>>.FalloMultiple(
                new Dictionary<string, string[]> { ["perfil"] = errores.ToArray() });

        await uow.EjecutarAsync(async ctUow =>
        {
            await repo.ReemplazarPerfilPuestoAsync(puesto, tuplas, ctUow);
            await auditoria.RegistrarAsync(
                AccionesAuditoria.Modificacion,
                nameof(Puesto),
                puesto.Id,
                $"Operacion=ActualizacionPerfilRequerido;Dimensiones={tuplas.Count}",
                ctUow);
        }, ct);

        var actualizado = await repo.ObtenerPerfilPuestoAsync(puestoId, ct);
        return ResultadoGestion<IReadOnlyList<PuestoDimensionDto>>.Ok(actualizado);
    }

    // ---------- Contrato C-3: IPerfilRequeridoLectura ----------

    public async Task<IReadOnlyList<RangoDimensionRequeridoDto>> ObtenerPorPuestoAsync(Guid puestoId, CancellationToken ct = default)
    {
        var perfil = await repo.ObtenerPerfilPuestoAsync(puestoId, ct);
        return perfil
            .Select(d => new RangoDimensionRequeridoDto(d.InstrumentoCodigo, d.DimensionCodigo, d.ValorMin, d.ValorMax))
            .ToList();
    }

    // ---------- Contrato C-2: IPostulacionLectura ----------

    Task<PostulacionLecturaDto?> IPostulacionLectura.ObtenerAsync(Guid postulacionId, CancellationToken ct) =>
        repo.ObtenerPostulacionLecturaAsync(postulacionId, ct);

    Task<PuestoLecturaDto?> IPostulacionLectura.ObtenerPuestoAsync(Guid puestoId, CancellationToken ct) =>
        repo.ObtenerPuestoLecturaAsync(puestoId, ct);

    async Task<Guid?> ICandidatoDelUsuarioLectura.ObtenerCandidatoIdAsync(Guid usuarioId, CancellationToken ct) =>
        (await repo.ObtenerCandidatoPorUsuarioAsync(usuarioId, ct))?.Id;

    // ---------- Postulaciones (GES-04) ----------

    public async Task<PaginadoDto<PostulacionDto>> ListarPostulacionesAsync(
        int page = 1,
        int pageSize = 10,
        Guid? puestoId = null,
        Guid? candidatoId = null,
        string? estado = null,
        CancellationToken ct = default)
    {
        var (p, ps) = NormalizarPaginacion(page, pageSize);

        if (currentUser.Rol == Roles.Candidato)
        {
            if (currentUser.CandidatoId is null)
                return new PaginadoDto<PostulacionDto>([], 0, p, ps);

            return await repo.ListarPostulacionesAsync(null, null, currentUser.CandidatoId, puestoId, estado, p, ps, ct);
        }

        Guid? filtroEmpresa = currentUser.Rol == Roles.Administrador ? null : currentUser.EmpresaId;
        Guid? filtroReclutador = currentUser.Rol == Roles.Administrador || filtroEmpresa is not null
            ? null
            : (currentUser.ReclutadorId ?? currentUser.UsuarioId);

        return await repo.ListarPostulacionesAsync(filtroEmpresa, filtroReclutador, candidatoId, puestoId, estado, p, ps, ct);
    }

    public async Task<ResultadoGestion<PostulacionDto>> ObtenerPostulacionAsync(Guid id, CancellationToken ct = default)
    {
        var lectura = await repo.ObtenerPostulacionLecturaAsync(id, ct);
        if (lectura is null || !PuedeAccederAPostulacion(lectura))
            return ResultadoGestion<PostulacionDto>.RecursoNoEncontrado();

        var dto = await repo.ObtenerPostulacionDtoAsync(id, ct);
        return dto is null
            ? ResultadoGestion<PostulacionDto>.RecursoNoEncontrado()
            : ResultadoGestion<PostulacionDto>.Ok(dto);
    }

    public async Task<ResultadoGestion<PostulacionDto>> CrearPostulacionAsync(CrearPostulacionRequest req, CancellationToken ct = default)
    {
        if (req.PuestoId == Guid.Empty)
            return ResultadoGestion<PostulacionDto>.Fallo("puestoId", "El puesto es obligatorio.");
        if (req.CandidatoId == Guid.Empty)
            return ResultadoGestion<PostulacionDto>.Fallo("candidatoId", "El candidato es obligatorio.");

        var puesto = await repo.ObtenerPuestoConPerfilAsync(req.PuestoId, ct);
        if (puesto is null || !PuedeAccederAEmpresa(puesto.EmpresaId))
            return ResultadoGestion<PostulacionDto>.RecursoNoEncontrado();
        if (!puesto.Activo)
            return ResultadoGestion<PostulacionDto>.Fallo("puestoId", "No se pueden registrar postulaciones en un puesto inactivo.");

        var empresa = await repo.ObtenerEmpresaAsync(puesto.EmpresaId, ct);
        if (empresa is not null && !empresa.Activa)
            return ResultadoGestion<PostulacionDto>.Fallo("empresaId", "No se pueden registrar postulaciones en una empresa inactiva.");

        var candidato = await repo.ObtenerCandidatoAsync(req.CandidatoId, ct);
        if (candidato is null || candidato.Anonimizado)
            return ResultadoGestion<PostulacionDto>.Fallo("candidatoId", "El candidato seleccionado no existe o fue anonimizado.");

        if (await repo.ExistePostulacionAsync(req.PuestoId, req.CandidatoId, ct))
            return ResultadoGestion<PostulacionDto>.Fallo("candidatoId", "El candidato ya tiene una postulación activa o histórica para este puesto.");

        var reclutadorId = req.ReclutadorId ?? currentUser.ReclutadorId ?? currentUser.UsuarioId ?? Guid.Empty;
        if (reclutadorId == Guid.Empty)
            return ResultadoGestion<PostulacionDto>.Fallo("reclutadorId", "El reclutador responsable es obligatorio.");

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var postulacion = Postulacion.Registrar(req.PuestoId, req.CandidatoId, reclutadorId, ahora);

        await uow.EjecutarAsync(async ctUow =>
        {
            await repo.AgregarPostulacionAsync(postulacion, ctUow);
            await auditoria.RegistrarAsync(
                AccionesAuditoria.Creacion,
                nameof(Postulacion),
                postulacion.Id,
                $"Operacion=RegistroPostulacion;Estado={postulacion.Estado}",
                ctUow);
        }, ct);

        var dto = await repo.ObtenerPostulacionDtoAsync(postulacion.Id, ct);
        return ResultadoGestion<PostulacionDto>.Ok(dto!);
    }

    public async Task<ResultadoGestion<PostulacionDto>> CambiarEstadoPostulacionAsync(
        Guid id,
        string nuevoEstado,
        CancellationToken ct = default)
    {
        var lectura = await repo.ObtenerPostulacionLecturaAsync(id, ct);
        if (lectura is null || !PuedeAccederAPostulacion(lectura))
            return ResultadoGestion<PostulacionDto>.RecursoNoEncontrado();

        var postulacion = await repo.ObtenerPostulacionEntidadAsync(id, ct);
        if (postulacion is null)
            return ResultadoGestion<PostulacionDto>.RecursoNoEncontrado();

        try
        {
            await uow.EjecutarAsync(async ctUow =>
            {
                var estadoAnterior = postulacion.Estado;
                postulacion.CambiarEstado(nuevoEstado);
                await auditoria.RegistrarAsync(
                    AccionesAuditoria.Modificacion,
                    nameof(Postulacion),
                    postulacion.Id,
                    $"Operacion=CambioEstadoPostulacion;Desde={estadoAnterior};Hacia={postulacion.Estado}",
                    ctUow);
            }, ct);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ResultadoGestion<PostulacionDto>.Fallo("estado", ex.Message);
        }

        var dto = await repo.ObtenerPostulacionDtoAsync(id, ct);
        return ResultadoGestion<PostulacionDto>.Ok(dto!);
    }

    // ---------- Candidatos (Administrador y Reclutador) ----------

    public async Task<PaginadoDto<CandidatoDto>> ListarCandidatosAsync(
        int page = 1,
        int pageSize = 10,
        string? q = null,
        CancellationToken ct = default)
    {
        var (p, ps) = NormalizarPaginacion(page, pageSize);
        Guid? filtroEmpresa = currentUser.Rol == Roles.Administrador ? null : currentUser.EmpresaId;
        Guid? reclutadorId = currentUser.Rol == Roles.Administrador ? null : (currentUser.ReclutadorId ?? currentUser.UsuarioId);

        var resultado = await repo.ListarCandidatosAsync(filtroEmpresa, reclutadorId, p, ps, q, ct);
        return resultado;
    }

    public async Task<ResultadoGestion<CandidatoDto>> ObtenerCandidatoAsync(Guid id, CancellationToken ct = default)
    {
        var cand = await repo.ObtenerCandidatoAsync(id, ct);
        if (cand is null) return ResultadoGestion<CandidatoDto>.RecursoNoEncontrado();

        if (!await PuedeAccederACandidatoAsync(cand.Id, ct))
            return ResultadoGestion<CandidatoDto>.RecursoNoEncontrado();

        await auditoria.RegistrarAsync(
            AccionesAuditoria.Consulta,
            nameof(Candidato),
            cand.Id,
            "Operacion=ConsultaDetalleCandidato",
            ct);

        var dto = await repo.ObtenerCandidatoDtoAsync(id, ct);
        return dto is null
            ? ResultadoGestion<CandidatoDto>.RecursoNoEncontrado()
            : ResultadoGestion<CandidatoDto>.Ok(dto);
    }

    public async Task<ResultadoGestion<CandidatoDto>> CrearOVincularCandidatoAsync(CrearCandidatoRequest req, CancellationToken ct = default)
    {
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(req.Nombre)) errores["nombre"] = ["El nombre es obligatorio."];
        if (string.IsNullOrWhiteSpace(req.Apellido)) errores["apellido"] = ["El apellido es obligatorio."];
        if (string.IsNullOrWhiteSpace(req.Email) || !req.Email.Contains('@')) errores["email"] = ["El correo no es válido."];

        var tieneTipo = !string.IsNullOrWhiteSpace(req.TipoDocumento);
        var tieneNumero = !string.IsNullOrWhiteSpace(req.NumeroDocumento);
        if (tieneTipo != tieneNumero)
            errores["numeroDocumento"] = ["El tipo y el número de documento deben informarse juntos."];

        if (errores.Count > 0) return ResultadoGestion<CandidatoDto>.FalloMultiple(errores);

        if (currentUser.EmpresaId is { } empId)
        {
            var emp = await repo.ObtenerEmpresaAsync(empId, ct);
            if (emp is not null && !emp.Activa)
                return ResultadoGestion<CandidatoDto>.Fallo("empresaId", "No se pueden realizar operaciones en una empresa inactiva.");
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var reclutadorResponsableId = currentUser.ReclutadorId ?? currentUser.UsuarioId ?? Guid.Empty;

        // D-06: si el documento ya existe en el sistema, se vincula a una postulación de la empresa sin revelar procesos ajenos.
        if (tieneTipo && tieneNumero)
        {
            var tipoNorm = req.TipoDocumento!.Trim().ToUpperInvariant();
            var numNorm = req.NumeroDocumento!.Trim();
            var existente = await repo.ObtenerCandidatoPorDocumentoAsync(tipoNorm, numNorm, ct);
            if (existente is not null)
            {
                await uow.EjecutarAsync(async ctUow =>
                {
                    await repo.AsegurarVinculoCandidatoEmpresaAsync(existente.Id, reclutadorResponsableId, req.PuestoId, ahora, ctUow);
                    await auditoria.RegistrarAsync(
                        AccionesAuditoria.Modificacion,
                        nameof(Candidato),
                        existente.Id,
                        "Operacion=VinculacionCandidatoExistente",
                        ctUow);
                }, ct);

                var dtoExistente = await repo.ObtenerCandidatoDtoAsync(existente.Id, ct);
                return ResultadoGestion<CandidatoDto>.Ok(dtoExistente!);
            }
        }

        // Si el candidato ya existe por correo (por ej. auto-registrado), también lo vinculamos al puesto.
        var existentePorEmail = await repo.ObtenerCandidatoPorEmailAsync(req.Email, ct);
        if (existentePorEmail is not null)
        {
            await uow.EjecutarAsync(async ctUow =>
            {
                await repo.AsegurarVinculoCandidatoEmpresaAsync(existentePorEmail.Id, reclutadorResponsableId, req.PuestoId, ahora, ctUow);
                await auditoria.RegistrarAsync(
                    AccionesAuditoria.Modificacion,
                    nameof(Candidato),
                    existentePorEmail.Id,
                    "Operacion=VinculacionCandidatoExistentePorEmail",
                    ctUow);
            }, ct);

            var dtoEmail = await repo.ObtenerCandidatoDtoAsync(existentePorEmail.Id, ct);
            return ResultadoGestion<CandidatoDto>.Ok(dtoEmail!);
        }

        var passwordInicial = string.IsNullOrWhiteSpace(req.Password)
            ? $"Cand!{Guid.NewGuid().ToString("N")[..8]}1aA"
            : req.Password;

        // GES-04: Candidato, su primera Postulacion y la entrada de auditoria se confirman juntos en IUnidadDeTrabajo.
        Candidato? nuevoCandidato = null;
        string? errorCreacionCuenta = null;
        string? errorPostulacion = null;
        try
        {
            await uow.EjecutarAsync(async ctUow =>
            {
                var candidatoBorrador = Candidato.RegistrarCompleto(
                    Guid.NewGuid(),
                    req.Nombre,
                    req.Apellido,
                    req.TipoDocumento,
                    req.NumeroDocumento,
                    req.Telefono);

                await repo.AgregarCandidatoAsync(candidatoBorrador, ctUow);

                if (req.PuestoId is { } pid && pid != Guid.Empty)
                {
                    var puesto = await repo.ObtenerPuestoConPerfilAsync(pid, ctUow);
                    if (puesto is null || !PuedeAccederAEmpresa(puesto.EmpresaId) || !puesto.Activo)
                    {
                        errorPostulacion = "El puesto seleccionado no existe o está inactivo.";
                        throw new InvalidOperationException(errorPostulacion);
                    }
                }

                // Quitar el borrador antes de que UserManager guarde el Usuario en el mismo DbContext.
                await repo.DescartarCandidatoEnMemoriaAsync(candidatoBorrador, ctUow);

                var cuenta = await identidad.CrearCuentaConRolAsync(req.Email.Trim(), passwordInicial, Roles.Candidato, ctUow);
                if (cuenta.Usuario is null)
                {
                    errorCreacionCuenta = cuenta.Errores.FirstOrDefault() ?? "No se pudo crear la cuenta del candidato.";
                    throw new InvalidOperationException(errorCreacionCuenta);
                }

                nuevoCandidato = Candidato.RegistrarCompleto(
                    cuenta.Usuario.Id,
                    req.Nombre,
                    req.Apellido,
                    req.TipoDocumento,
                    req.NumeroDocumento,
                    req.Telefono);

                await repo.AgregarCandidatoAsync(nuevoCandidato, ctUow);
                await repo.AsegurarVinculoCandidatoEmpresaAsync(nuevoCandidato.Id, reclutadorResponsableId, req.PuestoId, ahora, ctUow);
                await auditoria.RegistrarAsync(
                    AccionesAuditoria.Creacion,
                    nameof(Candidato),
                    nuevoCandidato.Id,
                    "Operacion=AltaCandidato",
                    ctUow);
            }, ct);
        }
        catch (InvalidOperationException) when (errorCreacionCuenta is not null)
        {
            return ResultadoGestion<CandidatoDto>.Fallo("email", errorCreacionCuenta);
        }
        catch (InvalidOperationException) when (errorPostulacion is not null)
        {
            return ResultadoGestion<CandidatoDto>.Fallo("puestoId", errorPostulacion);
        }

        var dto = await repo.ObtenerCandidatoDtoAsync(nuevoCandidato!.Id, ct);
        return ResultadoGestion<CandidatoDto>.Ok(dto!);
    }

    public async Task<ResultadoGestion<CandidatoDto>> EditarCandidatoAsync(Guid id, EditarCandidatoRequest req, CancellationToken ct = default)
    {
        var cand = await repo.ObtenerCandidatoAsync(id, ct);
        if (cand is null || !await PuedeAccederACandidatoAsync(cand.Id, ct))
            return ResultadoGestion<CandidatoDto>.RecursoNoEncontrado();

        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(req.Nombre)) errores["nombre"] = ["El nombre es obligatorio."];
        if (string.IsNullOrWhiteSpace(req.Apellido)) errores["apellido"] = ["El apellido es obligatorio."];

        var tieneTipo = !string.IsNullOrWhiteSpace(req.TipoDocumento);
        var tieneNumero = !string.IsNullOrWhiteSpace(req.NumeroDocumento);
        if (tieneTipo != tieneNumero)
            errores["numeroDocumento"] = ["El tipo y el número de documento deben informarse juntos."];

        if (errores.Count > 0) return ResultadoGestion<CandidatoDto>.FalloMultiple(errores);

        if (tieneTipo && tieneNumero)
        {
            var tipoNorm = req.TipoDocumento!.Trim().ToUpperInvariant();
            var numNorm = req.NumeroDocumento!.Trim();
            if (await repo.ExisteDocumentoCandidatoAsync(tipoNorm, numNorm, id, ct))
                return ResultadoGestion<CandidatoDto>.Fallo("numeroDocumento", "Ya existe un candidato registrado con ese tipo y número de documento.");
        }

        try
        {
            await uow.EjecutarAsync(async ctUow =>
            {
                cand.ActualizarDatos(req.Nombre, req.Apellido, req.TipoDocumento, req.NumeroDocumento, req.Telefono);
                await auditoria.RegistrarAsync(
                    AccionesAuditoria.Modificacion,
                    nameof(Candidato),
                    cand.Id,
                    "Operacion=ActualizacionIdentidadCandidato",
                    ctUow);
            }, ct);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ResultadoGestion<CandidatoDto>.Fallo("general", ex.Message);
        }

        var dto = await repo.ObtenerCandidatoDtoAsync(id, ct);
        return ResultadoGestion<CandidatoDto>.Ok(dto!);
    }

    // ---------- Helpers ----------

    private bool PuedeAccederAEmpresa(Guid empresaId) =>
        currentUser.Rol == Roles.Administrador || currentUser.EmpresaId == empresaId;

    private bool PuedeAccederAPostulacion(PostulacionLecturaDto postulacion)
    {
        if (currentUser.Rol == Roles.Administrador) return true;
        if (currentUser.Rol == Roles.Candidato)
            return currentUser.CandidatoId is not null && currentUser.CandidatoId == postulacion.CandidatoId;
        if (postulacion.EmpresaId is { } empId && empId != Guid.Empty)
            return currentUser.EmpresaId == empId;
        return currentUser.ReclutadorId == postulacion.ReclutadorId || currentUser.UsuarioId == postulacion.ReclutadorId;
    }

    private async Task<bool> PuedeAccederACandidatoAsync(Guid candidatoId, CancellationToken ct)
    {
        if (currentUser.Rol == Roles.Administrador) return true;
        if (currentUser.Rol == Roles.Reclutador)
        {
            var empId = currentUser.EmpresaId ?? Guid.Empty;
            var recId = currentUser.ReclutadorId ?? currentUser.UsuarioId;
            return await repo.CandidatoTienePostulacionEnEmpresaAsync(candidatoId, empId, recId, ct);
        }
        return false;
    }

    private static (int Page, int PageSize) NormalizarPaginacion(int page, int pageSize) =>
        (page < 1 ? 1 : page, pageSize is < 1 or > 100 ? 10 : pageSize);

    private static Dictionary<string, string[]> ValidarCamposEmpresa(string razonSocial, string cuit, out string? cuitNormalizado)
    {
        cuitNormalizado = null;
        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(razonSocial))
            errores["razonSocial"] = ["La razón social es obligatoria."];

        try
        {
            cuitNormalizado = Empresa.ValidarYNormalizarCuit(cuit);
        }
        catch (ArgumentException ex)
        {
            errores["cuit"] = [ex.Message];
        }

        return errores;
    }

    private static EmpresaDto AEmpresaDto(Empresa e) =>
        new(e.Id, e.RazonSocial, e.Cuit, e.Activa, e.FechaAlta, e.UsuarioId);

    private static InvitacionReclutadorDto AInvitacionDto(InvitacionReclutador inv, string razonSocial, DateTime ahoraUtc) =>
        new(
            inv.Id,
            inv.EmpresaId,
            razonSocial,
            inv.Email,
            inv.NombreSugerido,
            inv.ApellidoSugerido,
            inv.Codigo,
            inv.CalcularEstadoEfectivo(ahoraUtc),
            inv.FechaCreacionUtc,
            inv.FechaExpiracionUtc,
            inv.RolEnEmpresa);

    private async Task<(Empresa? Empresa, ResultadoGestion<T>? Fallo)> ResolverEmpresaActivaAsync<T>(
        Guid? empresaSolicitadaId,
        string mensajeEmpresaInactiva,
        CancellationToken ct)
    {
        var empresaId = currentUser.Rol == Roles.Administrador ? empresaSolicitadaId : currentUser.EmpresaId;
        if (empresaId is null || empresaId == Guid.Empty)
            return (null, ResultadoGestion<T>.Fallo("empresaId", "La empresa es obligatoria."));

        var empresa = await repo.ObtenerEmpresaAsync(empresaId.Value, ct);
        if (empresa is null || !PuedeAccederAEmpresa(empresa.Id))
            return (null, ResultadoGestion<T>.RecursoNoEncontrado());
        if (!empresa.Activa)
            return (null, ResultadoGestion<T>.Fallo("empresaId", mensajeEmpresaInactiva));

        return (empresa, null);
    }
}
