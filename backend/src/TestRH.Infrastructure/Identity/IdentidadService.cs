using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using TestRH.Application.Auth;
using TestRH.Domain;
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

        var usuario = new Usuario { UserName = email, Email = email };
        var resultado = await usuarios.CreateAsync(usuario, password);
        if (resultado.Succeeded) resultado = await usuarios.AddToRoleAsync(usuario, Roles.Reclutador);
        if (resultado.Succeeded)
        {
            resultado = await usuarios.AddClaimsAsync(usuario, [
                new Claim(JwtRegisteredClaimNames.GivenName, nombre.Trim()),
                new Claim(JwtRegisteredClaimNames.FamilyName, apellido.Trim()),
            ]);
        }
        if (!resultado.Succeeded)
            return new ResultadoCreacion(null, resultado.Errors.Select(e => e.Description).Distinct().ToList());

        await tx.CommitAsync(ct);

        return new ResultadoCreacion(new UsuarioDto(usuario.Id, email, Roles.Reclutador, nombre.Trim()), []);
    }

    public async Task<UsuarioDto?> ValidarCredencialesAsync(string email, string password, CancellationToken ct)
    {
        var usuario = await usuarios.FindByEmailAsync(email);
        if (usuario is null) return null;

        // lockoutOnFailure: tras varios intentos fallidos la cuenta se bloquea un tiempo.
        var resultado = await acceso.CheckPasswordSignInAsync(usuario, password, lockoutOnFailure: true);
        return resultado.Succeeded ? await ADto(usuario, ct) : null;
    }

    public async Task<UsuarioDto?> ObtenerAsync(Guid usuarioId, CancellationToken ct)
    {
        var usuario = await usuarios.FindByIdAsync(usuarioId.ToString());
        return usuario is null ? null : await ADto(usuario, ct);
    }

    private async Task<UsuarioDto> ADto(Usuario usuario, CancellationToken ct)
    {
        var rol = (await usuarios.GetRolesAsync(usuario)).FirstOrDefault() ?? "";
        var candidato = await db.Candidatos
            .AsNoTracking()
            .Where(c => c.UsuarioId == usuario.Id)
            .Select(c => new { c.Id, c.Nombre })
            .FirstOrDefaultAsync(ct);
        var nombre = candidato?.Nombre;
        var claims = await usuarios.GetClaimsAsync(usuario);
        if (nombre is null)
        {
            nombre = claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.GivenName)?.Value;
        }

        Guid? empresaId = Guid.TryParse(claims.FirstOrDefault(c => c.Type == Auth.JwtTokenService.ClaimEmpresaId)?.Value, out var empClaim)
            ? empClaim
            : null;
        Guid? reclutadorId = Guid.TryParse(claims.FirstOrDefault(c => c.Type == Auth.JwtTokenService.ClaimReclutadorId)?.Value, out var recClaim)
            ? recClaim
            : null;

        return new UsuarioDto(
            usuario.Id,
            usuario.Email!,
            rol,
            nombre,
            EmpresaId: empresaId,
            ReclutadorId: reclutadorId,
            CandidatoId: candidato?.Id);
    }
}
