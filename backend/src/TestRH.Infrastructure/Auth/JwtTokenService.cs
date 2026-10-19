using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TestRH.Application.Auth;

namespace TestRH.Infrastructure.Auth;

/// <summary>Sección "Jwt" de la configuración. La clave va en user-secrets o variables de entorno, nunca en el repo.</summary>
public sealed class JwtOptions
{
    public const string Seccion = "Jwt";

    [Required] public string Issuer { get; set; } = "";
    [Required] public string Audience { get; set; } = "";

    /// <summary>HS256 necesita al menos 256 bits.</summary>
    [Required, MinLength(32, ErrorMessage = "Jwt:Key debe tener al menos 32 caracteres.")]
    public string Key { get; set; } = "";

    [Range(1, 24 * 60)] public int ExpiraMinutos { get; set; } = 60;

    public SymmetricSecurityKey ClaveFirma() => new(Encoding.UTF8.GetBytes(Key));
}

public sealed class JwtTokenService(IOptions<JwtOptions> opciones, TimeProvider reloj) : ITokenService
{
    public const string ClaimRol = "role";

    public TokenEmitido Emitir(UsuarioDto usuario)
    {
        var o = opciones.Value;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var expira = ahora.AddMinutes(o.ExpiraMinutos);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = o.Issuer,
            Audience = o.Audience,
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = expira,
            SigningCredentials = new SigningCredentials(o.ClaveFirma(), SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, usuario.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimRol, usuario.Rol),
            ]),
        });

        return new TokenEmitido(token, expira);
    }
}
