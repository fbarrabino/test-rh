using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.Gestion;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

[ApiController]
[Route("api/empresas")]
[Authorize(Roles = Roles.Administrador)]
public sealed class EmpresasController(GestionService servicio) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PaginadoDto<EmpresaDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] bool incluirInactivas = false,
        [FromQuery] string? q = null,
        CancellationToken ct = default) =>
        Ok(await servicio.ListarEmpresasAsync(page, pageSize, incluirInactivas, q, ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<EmpresaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid id, CancellationToken ct)
    {
        var dto = await servicio.ObtenerEmpresaAsync(id, ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    [HttpPost]
    [ProducesResponseType<EmpresaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear(GuardarEmpresaRequest req, CancellationToken ct)
    {
        var res = await servicio.CrearEmpresaAsync(req, ct);
        if (!res.Exito) return ResponderError(res);
        return Created($"/api/empresas/{res.Valor!.Id}", res.Valor);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<EmpresaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Editar(Guid id, GuardarEmpresaRequest req, CancellationToken ct)
    {
        var res = await servicio.EditarEmpresaAsync(id, req, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPatch("{id:guid}/estado")]
    [ProducesResponseType<EmpresaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(Guid id, CambiarEstadoEmpresaRequest req, CancellationToken ct)
    {
        var res = await servicio.CambiarEstadoEmpresaAsync(id, req.Activa, ct);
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
