using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using TestRH.Application.IA;
using TestRH.Domain;
using TestRH.Infrastructure.Auth;

namespace TestRH.Api.Controllers;

/// <summary>
/// Contrato C-7: reporte devolutivo al candidato (RF-11, docs/arquitectura/contratos-ia.md).
/// El Administrador lo genera, lo lee y lo marca revisado (D-07, D-16); el candidato solo ve el suyo ya revisado.
/// </summary>
[ApiController]
[Route("api")]
public sealed class ReportesIAController(IAnalisisIA ia) : ControllerBase
{
    [HttpPost("evaluaciones/{evaluacionId:guid}/reporte")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType<ReporteRevisionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Generar(Guid evaluacionId, CancellationToken ct)
    {
        var r = await ia.GenerarReporteAsync(evaluacionId, Rol(), ct);
        return r.Resultado switch
        {
            ResultadoPedidoIA.Ok => Ok(r.Reporte),
            ResultadoPedidoIA.NoCorregida => Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "La evaluación todavía no está corregida: el reporte se genera sobre puntajes ya calculados."),
            ResultadoPedidoIA.NoDisponible => Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                detail: "La IA no está disponible en este momento. La evaluación y sus puntajes no se ven afectados; probá de nuevo más tarde."),
            _ => NotFound(),
        };
    }

    [HttpGet("evaluaciones/{evaluacionId:guid}/reporte")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType<ReporteRevisionDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Obtener(Guid evaluacionId, CancellationToken ct)
    {
        var r = await ia.ObtenerReporteAsync(evaluacionId, Rol(), ct);
        return r.Resultado == ResultadoPedidoIA.Ok ? Ok(r.Reporte) : NotFound();
    }

    [HttpPut("evaluaciones/{evaluacionId:guid}/reporte/revision")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarcarRevisado(Guid evaluacionId, CancellationToken ct) =>
        await ia.MarcarReporteRevisadoAsync(evaluacionId, Rol(), ct) switch
        {
            ResultadoPedidoIA.Ok => NoContent(),
            ResultadoPedidoIA.SinReporte => Problem(
                statusCode: StatusCodes.Status409Conflict,
                detail: "Todavía no hay un reporte generado para revisar."),
            _ => NotFound(),
        };

    /// <summary>404 si la evaluación no es del candidato, si no hay reporte o si todavía no fue revisado (D-16).</summary>
    [HttpGet("mis-evaluaciones/{evaluacionId:guid}/reporte")]
    [Authorize(Roles = Roles.Candidato)]
    [ProducesResponseType<ReporteCandidatoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPropio(Guid evaluacionId, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var usuarioId)) return Unauthorized();
        return await ia.ObtenerReporteCandidatoAsync(evaluacionId, usuarioId, Rol(), ct) is { } reporte ? Ok(reporte) : NotFound();
    }

    /// <summary>El mismo reporte revisado como archivo de texto (UTF-8), con el aviso de uso de IA. Mismas reglas de 404.</summary>
    [HttpGet("mis-evaluaciones/{evaluacionId:guid}/reporte/descarga")]
    [Authorize(Roles = Roles.Candidato)]
    [Produces("text/plain")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DescargarPropio(Guid evaluacionId, CancellationToken ct)
    {
        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var usuarioId)) return Unauthorized();
        return await ia.DescargarReporteCandidatoAsync(evaluacionId, usuarioId, Rol(), ct) is { } archivo
            ? File(Encoding.UTF8.GetBytes(archivo.Contenido), "text/plain; charset=utf-8", archivo.NombreArchivo)
            : NotFound();
    }

    private string Rol() => User.FindFirst(JwtTokenService.ClaimRol)?.Value ?? "";
}
