using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.Gestion;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

[ApiController]
[Authorize]
public sealed class SolicitudesDerechosController(DerechosDatosService servicio) : ControllerBase
{
    [HttpGet("api/solicitudes-derechos")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Candidato}")]
    [ProducesResponseType<PaginadoDto<SolicitudDerechosDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? estado = null,
        [FromQuery] string? tipo = null,
        CancellationToken ct = default) =>
        Ok(await servicio.ListarSolicitudesAsync(page, pageSize, estado, tipo, ct));

    [HttpPost("api/solicitudes-derechos")]
    [Authorize(Roles = Roles.Candidato)]
    [ProducesResponseType<SolicitudDerechosDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Crear(CrearSolicitudDerechosRequest req, CancellationToken ct)
    {
        var res = await servicio.CrearSolicitudAsync(req, ct);
        if (!res.Exito) return ResponderError(res);
        return Created($"/api/solicitudes-derechos/{res.Valor!.Id}", res.Valor);
    }

    [HttpPatch("api/solicitudes-derechos/{id:guid}")]
    [Authorize(Roles = Roles.Administrador)]
    [ProducesResponseType<SolicitudDerechosDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Resolver(Guid id, ResolverSolicitudDerechosRequest req, CancellationToken ct)
    {
        var res = await servicio.ResolverSolicitudAsync(id, req, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpGet("api/mis-datos/exportar")]
    [Authorize(Roles = Roles.Candidato)]
    [ProducesResponseType<ExportacionDatosCandidatoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportarMisDatos(CancellationToken ct)
    {
        var res = await servicio.ExportarMisDatosAsync(ct);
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
