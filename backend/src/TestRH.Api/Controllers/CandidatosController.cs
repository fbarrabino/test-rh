using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using TestRH.Application.Gestion;
using TestRH.Application.Psicometria;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

[ApiController]
[Route("api/candidatos")]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Reclutador}")]
public sealed class CandidatosController(GestionService gestion, EvaluacionService evaluaciones) : ControllerBase
{
    /// <summary>
    /// Cuando recibe <c>page</c> devuelve el listado paginado de <see cref="CandidatoDto"/> filtrado por empresa (C-9, GES-02).
    /// Sin <c>page</c> devuelve el listado de <see cref="CandidatoAsignableDto"/> para asignación de evaluaciones:
    /// el Administrador ve todos y el reclutador, solo los candidatos con una postulación suya o de su empresa (D-06, EVA-04).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] int? page = null,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? q = null,
        CancellationToken ct = default)
    {
        if (page is not null)
            return Ok(await gestion.ListarCandidatosAsync(page.Value, pageSize, q, ct));

        if (!Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var usuarioId)) return Unauthorized();
        return Ok(await evaluaciones.ListarCandidatosAsignablesAsync(usuarioId, User.IsInRole(Roles.Administrador), ct));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<CandidatoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid id, CancellationToken ct)
    {
        var res = await gestion.ObtenerCandidatoAsync(id, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPost]
    [ProducesResponseType<CandidatoDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear(CrearCandidatoRequest req, CancellationToken ct)
    {
        var res = await gestion.CrearOVincularCandidatoAsync(req, ct);
        if (!res.Exito) return ResponderError(res);
        return Created($"/api/candidatos/{res.Valor!.Id}", res.Valor);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<CandidatoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Editar(Guid id, EditarCandidatoRequest req, CancellationToken ct)
    {
        var res = await gestion.EditarCandidatoAsync(id, req, ct);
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
