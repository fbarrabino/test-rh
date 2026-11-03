using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using TestRH.Application.IA;
using TestRH.Domain;
using TestRH.Infrastructure.Auth;

namespace TestRH.Api.Controllers;

/// <summary>Contrato C-7: informe de perfil con IA (docs/arquitectura/contratos-ia.md).</summary>
[ApiController]
[Authorize(Roles = $"{Roles.Reclutador},{Roles.Empresa},{Roles.Administrador}")]
[Route("api/evaluaciones/{evaluacionId:guid}/informe")]
public sealed class InformesIAController(IAnalisisIA ia) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<InformeIADto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Generar(Guid evaluacionId, CancellationToken ct)
    {
        if (!TryUsuario(out var usuarioId, out var rol)) return Unauthorized();
        return Responder(await ia.GenerarInformeAsync(evaluacionId, usuarioId, rol, ct));
    }

    [HttpGet]
    [ProducesResponseType<InformeIADto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(Guid evaluacionId, CancellationToken ct)
    {
        if (!TryUsuario(out var usuarioId, out var rol)) return Unauthorized();
        return Responder(await ia.ObtenerInformeAsync(evaluacionId, usuarioId, rol, ct));
    }

    private IActionResult Responder(ResultadoInformeIA r) => r.Resultado switch
    {
        ResultadoPedidoIA.Ok => Ok(r.Informe),
        ResultadoPedidoIA.NoCorregida => Problem(
            statusCode: StatusCodes.Status409Conflict,
            detail: "La evaluación todavía no está corregida: el informe se genera sobre puntajes ya calculados."),
        ResultadoPedidoIA.NoDisponible => Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            detail: "La IA no está disponible en este momento. La evaluación y sus puntajes no se ven afectados; probá de nuevo más tarde."),
        _ => NotFound(),
    };

    private bool TryUsuario(out Guid usuarioId, out string rol)
    {
        rol = User.FindFirst(JwtTokenService.ClaimRol)?.Value ?? "";
        return Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out usuarioId);
    }
}
