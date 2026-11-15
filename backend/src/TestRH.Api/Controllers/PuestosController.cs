using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.Gestion;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

[ApiController]
[Route("api/puestos")]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
public sealed class PuestosController(GestionService servicio) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PaginadoDto<PuestoDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] bool incluirInactivos = false,
        [FromQuery] string? q = null,
        CancellationToken ct = default) =>
        Ok(await servicio.ListarPuestosAsync(page, pageSize, incluirInactivos, q, ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<PuestoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid id, CancellationToken ct)
    {
        var res = await servicio.ObtenerPuestoAsync(id, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
    [ProducesResponseType<PuestoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Crear(CrearPuestoRequest req, CancellationToken ct)
    {
        var res = await servicio.CrearPuestoAsync(req, ct);
        if (!res.Exito) return ResponderError(res);
        return Created($"/api/puestos/{res.Valor!.Id}", res.Valor);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
    [ProducesResponseType<PuestoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Editar(Guid id, EditarPuestoRequest req, CancellationToken ct)
    {
        var res = await servicio.EditarPuestoAsync(id, req, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPatch("{id:guid}/estado")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
    [ProducesResponseType<PuestoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(Guid id, CambiarEstadoPuestoRequest req, CancellationToken ct)
    {
        var res = await servicio.CambiarEstadoPuestoAsync(id, req.Activo, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(Guid id, CancellationToken ct)
    {
        var res = await servicio.EliminarPuestoAsync(id, ct);
        return res.Exito ? NoContent() : ResponderError(res);
    }

    [HttpGet("{id:guid}/perfil")]
    [ProducesResponseType<IReadOnlyList<PuestoDimensionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPerfil(Guid id, CancellationToken ct)
    {
        var res = await servicio.ObtenerPerfilPuestoAsync(id, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPut("{id:guid}/perfil")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
    [ProducesResponseType<IReadOnlyList<PuestoDimensionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GuardarPerfil(Guid id, [FromBody] IReadOnlyList<PuestoDimensionDto> perfil, CancellationToken ct)
    {
        var res = await servicio.GuardarPerfilPuestoAsync(id, perfil, ct);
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
