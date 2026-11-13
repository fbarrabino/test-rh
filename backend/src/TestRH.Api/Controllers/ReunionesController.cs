using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.Gestion;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

[ApiController]
[Route("api/reuniones")]
[Authorize]
public sealed class ReunionesController(ReunionesService servicio) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ReunionDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Listar([FromQuery] Guid? postulacionId = null, CancellationToken ct = default)
    {
        var res = await servicio.ListarAsync(postulacionId, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
    [ProducesResponseType<ReunionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Crear(CrearReunionRequest req, CancellationToken ct)
    {
        var res = await servicio.CrearAsync(req, ct);
        if (!res.Exito) return ResponderError(res);
        return Created($"/api/reuniones/{res.Valor!.Id}", res.Valor);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
    [ProducesResponseType<ReunionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reprogramar(Guid id, EditarReunionRequest req, CancellationToken ct)
    {
        var res = await servicio.ReprogramarAsync(id, req, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}")]
    [ProducesResponseType<ReunionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancelar(Guid id, CancellationToken ct)
    {
        var res = await servicio.CancelarAsync(id, ct);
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
