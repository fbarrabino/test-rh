using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.IA;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

/// <summary>
/// Consulta de las solicitudes al proveedor de IA (IA-05, RF-10): solo el Administrador.
/// Solo metadatos (fecha y hora, resultado, versión del modelo, duración); nunca el contenido enviado ni recibido.
/// </summary>
[ApiController]
[Authorize(Roles = Roles.Administrador)]
[Route("api/ia/solicitudes")]
public sealed class SolicitudesIAController(IConsultaSolicitudesIA consulta) : ControllerBase
{
    /// <param name="desde">UTC ISO-8601, inclusive (por ejemplo 2026-11-01T00:00:00Z).</param>
    /// <param name="hasta">UTC ISO-8601, exclusiva.</param>
    /// <param name="resultado">Exitosa, Error, Timeout, ProveedorNoDisponible, BloqueadaAnonimizacion o RechazadaGuardarrail.</param>
    /// <param name="page">Desde 1.</param>
    /// <param name="pageSize">Entre 1 y 100.</param>
    /// <param name="ct">Cancelación.</param>
    [HttpGet]
    [ProducesResponseType<SolicitudesIAPaginaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Consultar(
        [FromQuery] DateTimeOffset? desde,
        [FromQuery] DateTimeOffset? hasta,
        [FromQuery] string? resultado,
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = ServicioConsultaSolicitudesIA.PageSizePorDefecto)
    {
        var r = await consulta.ConsultarAsync(new ConsultaSolicitudesIA(desde, hasta, resultado, page, pageSize), ct);
        if (r.Pagina is not null) return Ok(r.Pagina);

        foreach (var e in r.Errores) ModelState.AddModelError(string.Empty, e);
        return ValidationProblem(ModelState);
    }
}
