using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;

namespace TestRH.Infrastructure.Identity;

internal static class SeederUsuariosHelper
{
    internal static async Task<Usuario?> AsegurarUsuarioAsync(
        UserManager<Usuario> usuarios,
        string email,
        string rol,
        string password,
        ILogger log,
        Guid? usuarioExistenteId = null,
        string? emailLegacy = null)
    {
        var usuario = usuarioExistenteId is { } id && id != Guid.Empty
            ? await usuarios.FindByIdAsync(id.ToString())
            : null;
        usuario ??= await usuarios.FindByEmailAsync(email);
        if (usuario is null && !string.IsNullOrWhiteSpace(emailLegacy))
            usuario = await usuarios.FindByEmailAsync(emailLegacy);

        if (usuario is null)
        {
            usuario = new Usuario { UserName = email, Email = email, EmailConfirmed = true };
            var creacion = await usuarios.CreateAsync(usuario, password);
            if (!creacion.Succeeded)
            {
                log.LogWarning("No se pudo crear el usuario {Rol}: {Errores}",
                    rol, string.Join("; ", creacion.Errors.Select(e => e.Description)));
                return null;
            }

            await usuarios.AddToRoleAsync(usuario, rol);
            return usuario;
        }

        if (!string.Equals(usuario.Email, email, StringComparison.OrdinalIgnoreCase) &&
            await usuarios.FindByEmailAsync(email) is null)
        {
            var resEmail = await usuarios.SetEmailAsync(usuario, email);
            var resUser = await usuarios.SetUserNameAsync(usuario, email);
            if (!resEmail.Succeeded || !resUser.Succeeded)
            {
                log.LogWarning("No se pudo actualizar el correo del usuario {Rol}: {Errores}",
                    rol, string.Join("; ", resEmail.Errors.Concat(resUser.Errors).Select(e => e.Description)));
            }
        }

        if (!usuario.EmailConfirmed)
        {
            usuario.EmailConfirmed = true;
            await usuarios.UpdateAsync(usuario);
        }

        if (!await usuarios.IsInRoleAsync(usuario, rol))
            await usuarios.AddToRoleAsync(usuario, rol);

        if (!await usuarios.CheckPasswordAsync(usuario, password))
        {
            if (await usuarios.HasPasswordAsync(usuario))
            {
                var rem = await usuarios.RemovePasswordAsync(usuario);
                if (!rem.Succeeded)
                {
                    log.LogWarning("No se pudo reemplazar la clave del usuario {Rol}: {Errores}",
                        rol, string.Join("; ", rem.Errors.Select(e => e.Description)));
                    return usuario;
                }
            }

            var resClave = await usuarios.AddPasswordAsync(usuario, password);
            if (!resClave.Succeeded)
            {
                log.LogWarning("No se pudo sincronizar la clave del usuario {Rol}: {Errores}",
                    rol, string.Join("; ", resClave.Errors.Select(e => e.Description)));
            }
        }

        if (await usuarios.IsLockedOutAsync(usuario) || await usuarios.GetAccessFailedCountAsync(usuario) > 0)
        {
            await usuarios.SetLockoutEndDateAsync(usuario, null);
            await usuarios.ResetAccessFailedCountAsync(usuario);
        }

        return usuario;
    }

    internal static async Task AsegurarClaimsNombreAsync(
        UserManager<Usuario> usuarios, Usuario usuario, string nombre, string apellido)
    {
        var claims = await usuarios.GetClaimsAsync(usuario);
        var nuevos = new List<Claim>();
        if (!claims.Any(c => c.Type == JwtRegisteredClaimNames.GivenName))
            nuevos.Add(new Claim(JwtRegisteredClaimNames.GivenName, nombre));
        if (!claims.Any(c => c.Type == JwtRegisteredClaimNames.FamilyName))
            nuevos.Add(new Claim(JwtRegisteredClaimNames.FamilyName, apellido));
        if (nuevos.Count > 0)
            await usuarios.AddClaimsAsync(usuario, nuevos);
    }
}
