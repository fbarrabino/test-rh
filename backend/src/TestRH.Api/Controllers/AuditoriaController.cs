using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.Auditoria;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

/// <summary>
/// Consulta de la bitácora de auditoría de solo inserción (RF-13, GES-06).
/// No expone operaciones de modificación ni eliminación, y solo es accesible para el rol Administrador.
/// </summary>
[ApiController]
[Route("api/auditoria")]
[Authorize(Roles = Roles.Administrador)]
public sealed class AuditoriaController(AuditoriaService servicio) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PaginadoAuditoriaDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? entidad = null,
        [FromQuery] Guid? usuarioId = null,
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        CancellationToken ct = default)
    {
        var resultado = await servicio.ConsultarAsync(
            new FiltroAuditoriaDto(page, pageSize, entidad, usuarioId, desde, hasta),
            ct);
        return Ok(resultado);
    }
}
