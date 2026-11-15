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
    public const string ClaimEmpresaId = "empresa_id";
    public const string ClaimReclutadorId = "reclutador_id";
    public const string ClaimCandidatoId = "candidato_id";
    public const string ClaimRolEnEmpresa = "rol_empresa";

    public TokenEmitido Emitir(UsuarioDto usuario)
    {
        var o = opciones.Value;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var expira = ahora.AddMinutes(o.ExpiraMinutos);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(ClaimRol, usuario.Rol),
        };
        if (usuario.EmpresaId is { } empId) claims.Add(new Claim(ClaimEmpresaId, empId.ToString()));
        if (usuario.ReclutadorId is { } recId) claims.Add(new Claim(ClaimReclutadorId, recId.ToString()));
        if (usuario.CandidatoId is { } candId) claims.Add(new Claim(ClaimCandidatoId, candId.ToString()));
        if (!string.IsNullOrWhiteSpace(usuario.RolEnEmpresa)) claims.Add(new Claim(ClaimRolEnEmpresa, usuario.RolEnEmpresa));

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = o.Issuer,
            Audience = o.Audience,
            IssuedAt = ahora,
            NotBefore = ahora,
            Expires = expira,
            SigningCredentials = new SigningCredentials(o.ClaveFirma(), SecurityAlgorithms.HmacSha256),
            Subject = new ClaimsIdentity(claims),
        });

        return new TokenEmitido(token, expira);
    }
}
