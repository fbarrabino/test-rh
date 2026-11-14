using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using TestRH.Application.Auth;

namespace TestRH.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    public const string CredencialesInvalidas = "Correo o contraseña incorrectos.";

    /// <summary>Registro público: crea una cuenta de Candidato o Reclutador.</summary>
    [AllowAnonymous]
    [HttpPost("registro")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Registrar(RegistroRequest req, CancellationToken ct)
    {
        var resultado = await auth.RegistrarAsync(req, ct);
        if (!resultado.Exito)
        {
            foreach (var error in resultado.Errores) ModelState.AddModelError(string.Empty, error);
            return ValidationProblem(ModelState);
        }
        return CreatedAtAction(nameof(UsuarioActual), resultado.Respuesta);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest req, CancellationToken ct)
    {
        var respuesta = await auth.LoginAsync(req, ct);
        return respuesta is null
            ? Problem(CredencialesInvalidas, statusCode: StatusCodes.Status401Unauthorized)
            : Ok(respuesta);
    }

    /// <summary>Usuario de la sesión actual, resuelto en el servidor a partir del token.</summary>
    [Authorize]
    [HttpGet("usuario-actual")]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UsuarioActual(CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id)) return Unauthorized();
        var usuario = await auth.ObtenerUsuarioAsync(id, ct);
        return usuario is null ? Unauthorized() : Ok(usuario);
    }

    /// <summary>Revoca el token JWT actual hasta su expiración natural (H-02 / #39).</summary>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout([FromServices] IRegistroTokensRevocados revocados, [FromServices] TimeProvider reloj)
    {
        var jti = User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        if (!string.IsNullOrWhiteSpace(jti))
        {
            var expClaim = User.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;
            var expiraUtc = long.TryParse(expClaim, out var epoch)
                ? DateTimeOffset.FromUnixTimeSeconds(epoch).UtcDateTime
                : reloj.GetUtcNow().UtcDateTime.AddHours(1);
            revocados.Revocar(jti, expiraUtc);
        }
        return NoContent();
    }
}
