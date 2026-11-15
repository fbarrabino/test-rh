using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.Psicometria;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

[ApiController]
[Authorize(Roles = $"{Roles.Reclutador},{Roles.Administrador},{Roles.Empresa}")]
[Route("api")]
public sealed class InstrumentosController(InstrumentoService servicio) : ControllerBase
{
    [HttpGet("instrumentos")]
    [ProducesResponseType<IReadOnlyList<InstrumentoResumenDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken ct) =>
        Ok(await servicio.ListarAsync(ct));

    [HttpGet("instrumentos/catalogo")]
    [ProducesResponseType<IReadOnlyList<InstrumentoCatalogoDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Catalogo(CancellationToken ct) =>
        Ok(await servicio.ListarCatalogoVigenteAsync(ct));

    [HttpGet("instrumentos/predeterminados")]
    [ProducesResponseType<IReadOnlyList<PlantillaPredeterminadaDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarPredeterminados(CancellationToken ct) =>
        Ok(await servicio.ListarPlantillasPredeterminadasAsync(ct));

    [HttpPost("instrumentos/predeterminados/{codigo}")]
    [Authorize(Roles = Roles.Administrador)] // D-07: solo Administrador escribe
    [ProducesResponseType<InstrumentoDetalleDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> InstalarPredeterminado(string codigo, CancellationToken ct)
    {
        var resultado = await servicio.InstalarPlantillaPredeterminadaAsync(codigo, ct);
        if (!resultado.Exito) return ErroresDeValidacion(resultado.Errores);

        return CreatedAtAction(nameof(Obtener), new { id = resultado.Valor!.Id }, resultado.Valor);
    }

    [HttpGet("instrumentos/{id:guid}")]
    [ProducesResponseType<InstrumentoDetalleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid id, CancellationToken ct)
    {
        var detalle = await servicio.ObtenerAsync(id, ct);
        return detalle is null ? NotFound() : Ok(detalle);
    }

    [HttpPost("instrumentos")]
    [Authorize(Roles = Roles.Administrador)] // D-07: solo Administrador escribe
    [ProducesResponseType<InstrumentoDetalleDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear(GuardarInstrumentoRequest req, CancellationToken ct)
    {
        var resultado = await servicio.CrearAsync(req, ct);
        if (!resultado.Exito) return ErroresDeValidacion(resultado.Errores);

        return CreatedAtAction(nameof(Obtener), new { id = resultado.Valor!.Id }, resultado.Valor);
    }

    [HttpPut("instrumentos/{id:guid}")]
    [Authorize(Roles = Roles.Administrador)] // D-07: solo Administrador escribe
    [ProducesResponseType<InstrumentoDetalleDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Editar(Guid id, GuardarInstrumentoRequest req, CancellationToken ct)
    {
        var resultado = await servicio.EditarAsync(id, req, ct);
        if (!resultado.Exito)
        {
            if (resultado.Errores.Contains("El instrumento no existe.")) return NotFound();
            return ErroresDeValidacion(resultado.Errores);
        }

        return Ok(resultado.Valor);
    }

    public sealed record CambiarEstadoRequest(bool Activo);

    [HttpPatch("instrumentos/{id:guid}/estado")]
    [Authorize(Roles = Roles.Administrador)] // D-07: solo Administrador escribe
    [ProducesResponseType<InstrumentoResumenDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(Guid id, CambiarEstadoRequest req, CancellationToken ct)
    {
        var resultado = await servicio.CambiarEstadoAsync(id, req.Activo, ct);
        return resultado.Exito ? Ok(resultado.Valor) : NotFound();
    }

    [HttpPost("instrumentos/importar")]
    [Authorize(Roles = Roles.Administrador)] // D-07: solo Administrador escribe
    [ProducesResponseType<InstrumentoDetalleDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Importar(ImportarInstrumentoRequest req, CancellationToken ct)
    {
        var resultado = await servicio.ImportarJsonAsync(req, ct);
        if (!resultado.Exito) return ErroresDeValidacion(resultado.Errores);

        return CreatedAtAction(nameof(Obtener), new { id = resultado.Valor!.Id }, resultado.Valor);
    }

    [HttpGet("baterias")]
    [ProducesResponseType<IReadOnlyList<BateriaDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarBaterias(CancellationToken ct) =>
        Ok(await servicio.ListarBateriasAsync(ct));

    [HttpPost("baterias")]
    [Authorize(Roles = Roles.Administrador)] // D-07: solo Administrador escribe
    [ProducesResponseType<BateriaDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CrearBateria(CrearBateriaRequest req, CancellationToken ct)
    {
        var resultado = await servicio.CrearBateriaAsync(req, ct);
        if (!resultado.Exito) return ErroresDeValidacion(resultado.Errores);

        return Created("/api/baterias", resultado.Valor);
    }

    [HttpPut("baterias/{id:guid}")]
    [Authorize(Roles = Roles.Administrador)] // D-07: solo Administrador escribe
    [ProducesResponseType<BateriaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EditarBateria(Guid id, EditarBateriaRequest req, CancellationToken ct)
    {
        var resultado = await servicio.EditarBateriaAsync(id, req, ct);
        if (resultado is null) return NotFound();
        if (!resultado.Exito) return ErroresDeValidacion(resultado.Errores);

        return Ok(resultado.Valor);
    }

    [HttpPatch("baterias/{id:guid}/estado")]
    [Authorize(Roles = Roles.Administrador)] // D-07: solo Administrador escribe
    [ProducesResponseType<BateriaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstadoBateria(Guid id, CambiarEstadoBateriaRequest req, CancellationToken ct)
    {
        var resultado = await servicio.CambiarEstadoBateriaAsync(id, req.Activa, ct);
        if (resultado is null) return NotFound();
        if (!resultado.Exito) return ErroresDeValidacion(resultado.Errores);

        return Ok(resultado.Valor);
    }

    private ActionResult InvalidModel(IEnumerable<string> errores)
    {
        foreach (var e in errores) ModelState.AddModelError(string.Empty, e);
        return ValidationProblem(ModelState);
    }

    private ActionResult ErroresDeValidacion(IEnumerable<string> errores) => InvalidModel(errores);
}
