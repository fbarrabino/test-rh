using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.Gestion;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

[ApiController]
[Route("api/reclutadores")]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa}")]
public sealed class ReclutadoresController(GestionService servicio) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PaginadoDto<ReclutadorDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] bool incluirInactivos = false,
        [FromQuery] string? q = null,
        CancellationToken ct = default) =>
        Ok(await servicio.ListarReclutadoresAsync(page, pageSize, incluirInactivos, q, ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ReclutadorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid id, CancellationToken ct)
    {
        var res = await servicio.ObtenerReclutadorAsync(id, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPost]
    [ProducesResponseType<ReclutadorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Crear(CrearReclutadorRequest req, CancellationToken ct)
    {
        var res = await servicio.CrearReclutadorAsync(req, ct);
        if (!res.Exito) return ResponderError(res);
        return Created($"/api/reclutadores/{res.Valor!.Id}", res.Valor);
    }

    [HttpGet("independientes")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType<PaginadoDto<ReclutadorIndependienteDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarIndependientes(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? q = null,
        CancellationToken ct = default) =>
        Ok(await servicio.ListarReclutadoresIndependientesAsync(page, pageSize, q, ct));

    [HttpPost("vincular")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType<ReclutadorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Vincular(VincularReclutadorRequest req, CancellationToken ct)
    {
        var res = await servicio.VincularReclutadorAsync(req, ct);
        if (!res.Exito) return ResponderError(res);
        return Created($"/api/reclutadores/{res.Valor!.Id}", res.Valor);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ReclutadorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Editar(Guid id, EditarReclutadorRequest req, CancellationToken ct)
    {
        var res = await servicio.EditarReclutadorAsync(id, req, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPatch("{id:guid}/estado")]
    [ProducesResponseType<ReclutadorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(Guid id, CambiarEstadoReclutadorRequest req, CancellationToken ct)
    {
        var res = await servicio.CambiarEstadoReclutadorAsync(id, req.Activo, ct);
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
