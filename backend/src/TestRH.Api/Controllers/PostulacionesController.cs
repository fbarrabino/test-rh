using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.Gestion;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

[ApiController]
[Route("api/postulaciones")]
[Authorize]
public sealed class PostulacionesController(GestionService servicio) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PaginadoDto<PostulacionDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] Guid? puestoId = null,
        [FromQuery] Guid? candidatoId = null,
        [FromQuery] string? estado = null,
        CancellationToken ct = default) =>
        Ok(await servicio.ListarPostulacionesAsync(page, pageSize, puestoId, candidatoId, estado, ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<PostulacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid id, CancellationToken ct)
    {
        var res = await servicio.ObtenerPostulacionAsync(id, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
    [ProducesResponseType<PostulacionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Crear(CrearPostulacionRequest req, CancellationToken ct)
    {
        var res = await servicio.CrearPostulacionAsync(req, ct);
        if (!res.Exito) return ResponderError(res);
        return Created($"/api/postulaciones/{res.Valor!.Id}", res.Valor);
    }

    [HttpPatch("{id:guid}/estado")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
    [ProducesResponseType<PostulacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(Guid id, CambiarEstadoPostulacionRequest req, CancellationToken ct)
    {
        var res = await servicio.CambiarEstadoPostulacionAsync(id, req.Estado, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    private IActionResult ResponderError<T>(ResultadoGestion<T> res)
    {
        if (res.NoEncontrado) return NotFound();
        if (res.Prohibido) return Forbid();
        foreach (var (campo, mensajes) in res.Errores)
        {
            foreach (var m in mensajes) ModelState.AddModelError(campo, m);
        }
        return ValidationProblem(ModelState);
    }
}
