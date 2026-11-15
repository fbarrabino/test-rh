using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using TestRH.Application.Auth;
using TestRH.Domain;
using TestRH.Domain.Auditoria;
using TestRH.Domain.Gestion;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Infrastructure.Identity;

public sealed class IdentidadService(
    UserManager<Usuario> usuarios,
    SignInManager<Usuario> acceso,
    AppDbContext db) : IIdentidadService
{
    public async Task<ResultadoCreacion> RegistrarCandidatoAsync(
        string email, string password, string nombre, string apellido, CancellationToken ct)
    {
        // Usuario, rol y Candidato quedan todos o ninguno.
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var usuario = new Usuario { UserName = email, Email = email };
        var resultado = await usuarios.CreateAsync(usuario, password);
        if (resultado.Succeeded) resultado = await usuarios.AddToRoleAsync(usuario, Roles.Candidato);
        if (!resultado.Succeeded)
            return new ResultadoCreacion(null, resultado.Errors.Select(e => e.Description).Distinct().ToList());

        var candidato = Candidato.Registrar(usuario.Id, nombre, apellido);
        db.Candidatos.Add(candidato);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new ResultadoCreacion(
            new UsuarioDto(usuario.Id, email, Roles.Candidato, nombre, CandidatoId: candidato.Id),
            []);
    }

    public async Task<ResultadoCreacion> RegistrarReclutadorAsync(
        string email, string password, string nombre, string apellido, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var (usuario, errores) = await CrearUsuarioConNombreAsync(email, password, Roles.Reclutador, nombre, apellido);
        if (usuario is null)
            return new ResultadoCreacion(null, errores);

        await tx.CommitAsync(ct);

        return new ResultadoCreacion(new UsuarioDto(usuario.Id, email, Roles.Reclutador, nombre.Trim()), []);
    }

    public async Task<ResultadoCreacion> RegistrarReclutadorPorInvitacionAsync(
        string email, string password, string nombre, string apellido, string codigoInvitacion, CancellationToken ct)
    {
        var codigo = InvitacionReclutador.NormalizarCodigo(codigoInvitacion);
        if (string.IsNullOrEmpty(codigo))
            return new ResultadoCreacion(null, ["El código de invitación es obligatorio."]);

        var invitacion = await db.InvitacionesReclutador.FirstOrDefaultAsync(i => i.Codigo == codigo, ct);
        if (invitacion is null)
            return new ResultadoCreacion(null, ["El código de invitación no es válido o no existe."]);

        var ahora = DateTime.UtcNow;
        if (invitacion.Estado != EstadosInvitacion.Pendiente)
            return new ResultadoCreacion(null, ["La invitación ya fue utilizada, rechazada o revocada."]);
        if (!invitacion.EstaVigente(ahora))
            return new ResultadoCreacion(null, ["La invitación venció. Solicitá una nueva a la empresa."]);
        if (!invitacion.CorrespondeACorreo(email))
            return new ResultadoCreacion(null, ["Esta invitación corresponde a otro correo electrónico."]);

        var empresa = await db.Empresas.FirstOrDefaultAsync(e => e.Id == invitacion.EmpresaId, ct);
        if (empresa is null || !empresa.Activa)
            return new ResultadoCreacion(null, ["La empresa que emitió la invitación no se encuentra activa."]);

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var (usuario, errores) = await CrearUsuarioConNombreAsync(email, password, Roles.Reclutador, nombre, apellido);
        if (usuario is null)
            return new ResultadoCreacion(null, errores);

        var reclutador = Reclutador.Crear(usuario.Id, empresa.Id, nombre, apellido, rolEnEmpresa: invitacion.RolEnEmpresa);
        db.Reclutadores.Add(reclutador);
        invitacion.Aceptar(reclutador.Id, ahora);
        db.BitacorasAuditoria.Add(BitacoraAuditoria.Crear(
            usuario.Id,
            ahora,
            AccionesAuditoria.Creacion,
            nameof(Reclutador),
            reclutador.Id,
            "Operacion=RegistroPorInvitacion"));

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new ResultadoCreacion(
            new UsuarioDto(
                usuario.Id,
                email,
                Roles.Reclutador,
                reclutador.Nombre,
                EmpresaId: empresa.Id,
                ReclutadorId: reclutador.Id,
                RolEnEmpresa: reclutador.RolEnEmpresa),
            []);
    }

    public async Task<ResultadoCreacion> RegistrarReclutadorConEmpresaAsync(
        string email, string password, string nombre, string apellido, string razonSocial, string cuitNormalizado, CancellationToken ct)
    {
        if (await db.Empresas.IgnoreQueryFilters().AnyAsync(e => e.Cuit == cuitNormalizado, ct))
            return new ResultadoCreacion(null, ["Ya existe una empresa registrada con ese CUIT."]);

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var (usuario, errores) = await CrearUsuarioConNombreAsync(email, password, Roles.Reclutador, nombre, apellido);
        if (usuario is null)
            return new ResultadoCreacion(null, errores);

        var ahora = DateTime.UtcNow;
        var empresa = Empresa.Crear(razonSocial, cuitNormalizado, ahora, usuario.Id);
        var reclutador = Reclutador.Crear(usuario.Id, empresa.Id, nombre, apellido, rolEnEmpresa: RolesEnEmpresa.Dueno);
        db.Empresas.Add(empresa);
        db.Reclutadores.Add(reclutador);
        db.BitacorasAuditoria.Add(BitacoraAuditoria.Crear(
            usuario.Id,
            ahora,
            AccionesAuditoria.Creacion,
            nameof(Empresa),
            empresa.Id,
            "Operacion=AutoregistroReclutadorDuenoEmpresa"));

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new ResultadoCreacion(
            new UsuarioDto(
                usuario.Id,
                email,
                Roles.Reclutador,
                reclutador.Nombre,
                EmpresaId: empresa.Id,
                ReclutadorId: reclutador.Id,
                RolEnEmpresa: reclutador.RolEnEmpresa),
            []);
    }

    public async Task<ResultadoCreacion> RegistrarEmpresaAsync(
        string email, string password, string nombre, string apellido, string razonSocial, string cuitNormalizado, CancellationToken ct)
    {
        if (await db.Empresas.IgnoreQueryFilters().AnyAsync(e => e.Cuit == cuitNormalizado, ct))
            return new ResultadoCreacion(null, ["Ya existe una empresa registrada con ese CUIT."]);

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var (usuario, errores) = await CrearUsuarioConNombreAsync(email, password, Roles.Empresa, nombre, apellido);
        if (usuario is null)
            return new ResultadoCreacion(null, errores);

        var ahora = DateTime.UtcNow;
        var empresa = Empresa.Crear(razonSocial, cuitNormalizado, ahora, usuario.Id);
        db.Empresas.Add(empresa);
        db.BitacorasAuditoria.Add(BitacoraAuditoria.Crear(
            usuario.Id,
            ahora,
            AccionesAuditoria.Creacion,
            nameof(Empresa),
            empresa.Id,
            "Operacion=AutoregistroEmpresa"));

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new ResultadoCreacion(
            new UsuarioDto(
                usuario.Id,
                email,
                Roles.Empresa,
                empresa.RazonSocial,
                EmpresaId: empresa.Id),
            []);
    }

    private async Task<(Usuario? Usuario, IReadOnlyList<string> Errores)> CrearUsuarioConNombreAsync(
        string email, string password, string rol, string nombre, string apellido)
    {
        var usuario = new Usuario { UserName = email, Email = email };
        var resultado = await usuarios.CreateAsync(usuario, password);
        if (resultado.Succeeded) resultado = await usuarios.AddToRoleAsync(usuario, rol);
        if (resultado.Succeeded)
        {
            resultado = await usuarios.AddClaimsAsync(usuario, [
                new Claim(JwtRegisteredClaimNames.GivenName, nombre.Trim()),
                new Claim(JwtRegisteredClaimNames.FamilyName, apellido.Trim()),
            ]);
        }

        if (!resultado.Succeeded)
            return (null, resultado.Errors.Select(e => e.Description).Distinct().ToList());

        return (usuario, []);
    }

    public async Task<ResultadoCreacion> CrearCuentaConRolAsync(
        string email, string password, string rol, CancellationToken ct)
    {
        var usuario = new Usuario { UserName = email, Email = email };
        var resultado = await usuarios.CreateAsync(usuario, password);
        if (resultado.Succeeded) resultado = await usuarios.AddToRoleAsync(usuario, rol);
        if (!resultado.Succeeded)
            return new ResultadoCreacion(null, resultado.Errors.Select(e => e.Description).Distinct().ToList());

        return new ResultadoCreacion(new UsuarioDto(usuario.Id, email, rol, null), []);
    }

    public async Task<UsuarioDto?> ValidarCredencialesAsync(string email, string password, CancellationToken ct)
    {
        var usuario = await usuarios.FindByEmailAsync(email);
        if (usuario is null) return null;

        // lockoutOnFailure: tras varios intentos fallidos la cuenta se bloquea un tiempo.
        var resultado = await acceso.CheckPasswordSignInAsync(usuario, password, lockoutOnFailure: true);
        if (!resultado.Succeeded) return null;

        if (!await EstaHabilitadoEnGestionAsync(usuario.Id, ct))
            return null;

        return await ADto(usuario, ct);
    }

    public async Task<UsuarioDto?> ObtenerAsync(Guid usuarioId, CancellationToken ct)
    {
        var usuario = await usuarios.FindByIdAsync(usuarioId.ToString());
        return usuario is null ? null : await ADto(usuario, ct);
    }

    private async Task<bool> EstaHabilitadoEnGestionAsync(Guid usuarioId, CancellationToken ct)
    {
        var reclutador = await db.Reclutadores
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.UsuarioId == usuarioId, ct);
        if (reclutador is not null)
        {
            if (!reclutador.Activo) return false;
            var empRec = await db.Empresas.AsNoTracking().FirstOrDefaultAsync(e => e.Id == reclutador.EmpresaId, ct);
            if (empRec is not null && !empRec.Activa) return false;
        }

        var empresaPropia = await db.Empresas
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UsuarioId == usuarioId, ct);
        if (empresaPropia is not null && !empresaPropia.Activa)
            return false;

        var candidato = await db.Candidatos
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UsuarioId == usuarioId, ct);
        if (candidato is not null && candidato.Anonimizado)
            return false;

        return true;
    }

    private async Task<UsuarioDto> ADto(Usuario usuario, CancellationToken ct)
    {
        var rol = (await usuarios.GetRolesAsync(usuario)).FirstOrDefault() ?? "";
        var candidato = await db.Candidatos
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuario.Id)
            .Select(c => new { c.Id, c.Nombre })
            .FirstOrDefaultAsync(ct);

        var reclutador = await db.Reclutadores
            .AsNoTracking()
            .Where(r => r.UsuarioId == usuario.Id)
            .Select(r => new { r.Id, r.EmpresaId, r.Nombre, r.RolEnEmpresa })
            .FirstOrDefaultAsync(ct);

        var empresa = await db.Empresas
            .AsNoTracking()
            .Where(e => e.UsuarioId == usuario.Id)
            .Select(e => new { e.Id, e.RazonSocial })
            .FirstOrDefaultAsync(ct);

        var nombre = candidato?.Nombre ?? reclutador?.Nombre ?? empresa?.RazonSocial;
        var claims = await usuarios.GetClaimsAsync(usuario);
        if (nombre is null)
        {
            nombre = claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.GivenName)?.Value;
        }

        Guid? empresaId = reclutador?.EmpresaId
            ?? empresa?.Id
            ?? (Guid.TryParse(claims.FirstOrDefault(c => c.Type == Auth.JwtTokenService.ClaimEmpresaId)?.Value, out var empClaim)
                ? empClaim
                : null);

        Guid? reclutadorId = reclutador?.Id
            ?? (Guid.TryParse(claims.FirstOrDefault(c => c.Type == Auth.JwtTokenService.ClaimReclutadorId)?.Value, out var recClaim)
                ? recClaim
                : null);

        string? rolEnEmpresa = reclutador?.RolEnEmpresa
            ?? claims.FirstOrDefault(c => c.Type == Auth.JwtTokenService.ClaimRolEnEmpresa)?.Value;

        IReadOnlyList<InvitacionUsuarioDto>? invitacionesPendientes = null;
        if (rol == Roles.Reclutador && reclutador is null && empresaId is null && !string.IsNullOrWhiteSpace(usuario.Email))
        {
            var ahora = DateTime.UtcNow;
            var emailMin = usuario.Email.Trim().ToLowerInvariant();
            var lista = await (from i in db.InvitacionesReclutador.AsNoTracking()
                               join e in db.Empresas.AsNoTracking() on i.EmpresaId equals e.Id
                               where i.Email.ToLower() == emailMin
                                     && i.Estado == EstadosInvitacion.Pendiente
                                     && i.FechaExpiracionUtc > ahora
                                     && e.Activa
                               orderby i.FechaCreacionUtc descending
                               select new InvitacionUsuarioDto(
                                   i.Id,
                                   i.EmpresaId,
                                   e.RazonSocial,
                                   i.Codigo,
                                   i.FechaExpiracionUtc,
                                   i.RolEnEmpresa))
                .ToListAsync(ct);
            if (lista.Count > 0) invitacionesPendientes = lista;
        }

        return new UsuarioDto(
            usuario.Id,
            usuario.Email!,
            rol,
            nombre,
            EmpresaId: empresaId,
            ReclutadorId: reclutadorId,
            CandidatoId: candidato?.Id,
            InvitacionesPendientes: invitacionesPendientes,
            RolEnEmpresa: rolEnEmpresa);
    }
}
