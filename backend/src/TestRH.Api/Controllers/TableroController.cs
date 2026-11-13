using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.Gestion;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

[ApiController]
[Route("api/tablero")]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
public sealed class TableroController(TableroService servicio) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PaginadoDto<FilaTableroDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Consultar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] Guid? puestoId = null,
        [FromQuery] string? candidato = null,
        [FromQuery] string? etapa = null,
        [FromQuery] Guid? empresaId = null,
        CancellationToken ct = default)
    {
        var resultado = await servicio.ConsultarAsync(
            new FiltroTableroRequest(page, pageSize, puestoId, candidato, etapa, empresaId),
            ct);
        return Ok(resultado);
    }
}
