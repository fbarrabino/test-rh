using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.Persistencia;
using TestRH.Domain;
using TestRH.Domain.Auditoria;
using TestRH.Domain.Gestion;

namespace TestRH.Application.Gestion;

/// <summary>
/// Servicios de aplicación para ABMC de empresas, reclutadores y candidatos con aislamiento entre empresas (GES-02, RF-02, RNF-01).
/// </summary>
public sealed class GestionService(
    IGestionRepositorio repo,
    IIdentidadService identidad,
    ICurrentUser currentUser,
    IAuditoriaRegistro auditoria,
    IUnidadDeTrabajo uow,
    TimeProvider reloj)
{
    // ---------- Empresas (solo Administrador) ----------

    public Task<PaginadoDto<EmpresaDto>> ListarEmpresasAsync(int page = 1, int pageSize = 10, bool incluirInactivas = false, CancellationToken ct = default)
    {
        var (p, ps) = NormalizarPaginacion(page, pageSize);
        return repo.ListarEmpresasAsync(p, ps, incluirInactivas, ct);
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

    public async Task<PaginadoDto<ReclutadorDto>> ListarReclutadoresAsync(int page = 1, int pageSize = 10, bool incluirInactivos = false, CancellationToken ct = default)
    {
        var (p, ps) = NormalizarPaginacion(page, pageSize);
        Guid? filtroEmpresa = currentUser.Rol == Roles.Administrador ? null : currentUser.EmpresaId;
        if (currentUser.Rol != Roles.Administrador && filtroEmpresa is null)
            return new PaginadoDto<ReclutadorDto>([], 0, p, ps);

        return await repo.ListarReclutadoresAsync(filtroEmpresa, p, ps, incluirInactivos, ct);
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
        if (errores.Count > 0) return ResultadoGestion<ReclutadorDto>.FalloMultiple(errores);

        var empresaId = currentUser.Rol == Roles.Administrador ? req.EmpresaId : currentUser.EmpresaId;
        if (empresaId is null || empresaId == Guid.Empty)
            return ResultadoGestion<ReclutadorDto>.Fallo("empresaId", "La empresa es obligatoria.");

        var empresa = await repo.ObtenerEmpresaAsync(empresaId.Value, ct);
        if (empresa is null || !PuedeAccederAEmpresa(empresa.Id))
            return ResultadoGestion<ReclutadorDto>.RecursoNoEncontrado();
        if (!empresa.Activa)
            return ResultadoGestion<ReclutadorDto>.Fallo("empresaId", "No se pueden dar de alta reclutadores en una empresa inactiva.");

        var creado = await identidad.CrearCuentaConRolAsync(req.Email.Trim(), req.Password, Roles.Reclutador, ct);
        if (creado.Usuario is null)
            return ResultadoGestion<ReclutadorDto>.Fallo("email", creado.Errores.FirstOrDefault() ?? "No se pudo crear el usuario.");

        var reclutador = Reclutador.Crear(creado.Usuario.Id, empresa.Id, req.Nombre, req.Apellido);
        await repo.AgregarReclutadorAsync(reclutador, ct);
        await repo.GuardarCambiosAsync(ct);

        return ResultadoGestion<ReclutadorDto>.Ok(new ReclutadorDto(
            reclutador.Id,
            empresa.Id,
            empresa.RazonSocial,
            reclutador.Nombre,
            reclutador.Apellido,
            creado.Usuario.Email,
            reclutador.Activo));
    }

    public async Task<ResultadoGestion<ReclutadorDto>> EditarReclutadorAsync(Guid id, EditarReclutadorRequest req, CancellationToken ct = default)
    {
        var rec = await repo.ObtenerReclutadorAsync(id, ct);
        if (rec is null || !PuedeAccederAEmpresa(rec.EmpresaId))
            return ResultadoGestion<ReclutadorDto>.RecursoNoEncontrado();

        var errores = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(req.Nombre)) errores["nombre"] = ["El nombre es obligatorio."];
        if (string.IsNullOrWhiteSpace(req.Apellido)) errores["apellido"] = ["El apellido es obligatorio."];
        if (errores.Count > 0) return ResultadoGestion<ReclutadorDto>.FalloMultiple(errores);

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

        rec.CambiarEstado(activo);
        await repo.GuardarCambiosAsync(ct);

        var dto = await repo.ObtenerReclutadorDtoAsync(id, ct);
        return ResultadoGestion<ReclutadorDto>.Ok(dto!);
    }

    // ---------- Candidatos (Administrador y Reclutador) ----------

    public async Task<PaginadoDto<CandidatoDto>> ListarCandidatosAsync(int page = 1, int pageSize = 10, CancellationToken ct = default)
    {
        var (p, ps) = NormalizarPaginacion(page, pageSize);
        Guid? filtroEmpresa = currentUser.Rol == Roles.Administrador ? null : currentUser.EmpresaId;
        Guid? reclutadorId = currentUser.Rol == Roles.Administrador ? null : (currentUser.ReclutadorId ?? currentUser.UsuarioId);

        var resultado = await repo.ListarCandidatosAsync(filtroEmpresa, reclutadorId, p, ps, ct);
        return resultado;
    }

    public async Task<ResultadoGestion<CandidatoDto>> ObtenerCandidatoAsync(Guid id, CancellationToken ct = default)
    {
        var cand = await repo.ObtenerCandidatoAsync(id, ct);
        if (cand is null) return ResultadoGestion<CandidatoDto>.RecursoNoEncontrado();

        if (! await PuedeAccederACandidatoAsync(cand.Id, ct))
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

        var passwordInicial = string.IsNullOrWhiteSpace(req.Password)
            ? $"Cand!{Guid.NewGuid().ToString("N")[..8]}1aA"
            : req.Password;

        var cuenta = await identidad.CrearCuentaConRolAsync(req.Email.Trim(), passwordInicial, Roles.Candidato, ct);
        if (cuenta.Usuario is null)
            return ResultadoGestion<CandidatoDto>.Fallo("email", cuenta.Errores.FirstOrDefault() ?? "No se pudo crear la cuenta del candidato.");

        Candidato? nuevoCandidato = null;
        await uow.EjecutarAsync(async ctUow =>
        {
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
}
