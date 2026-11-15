using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TestRH.Application.Auth;
using TestRH.Application.Gestion;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

[ApiController]
[Route("api/reclutadores")]
[Authorize]
public sealed class ReclutadoresController(GestionService servicio) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}", Policy = PoliticasAutorizacion.GestionEquipoEmpresa)]
    [ProducesResponseType<PaginadoDto<ReclutadorDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] bool incluirInactivos = false,
        [FromQuery] string? q = null,
        CancellationToken ct = default) =>
        Ok(await servicio.ListarReclutadoresAsync(page, pageSize, incluirInactivos, q, ct));

    [HttpGet("{id:guid}")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}", Policy = PoliticasAutorizacion.GestionEquipoEmpresa)]
    [ProducesResponseType<ReclutadorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(Guid id, CancellationToken ct)
    {
        var res = await servicio.ObtenerReclutadorAsync(id, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}", Policy = PoliticasAutorizacion.GestionEquipoEmpresa)]
    [ProducesResponseType<ReclutadorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Crear(CrearReclutadorRequest req, CancellationToken ct)
    {
        var res = await servicio.CrearReclutadorAsync(req, ct);
        if (!res.Exito) return ResponderError(res);
        return Created($"/api/reclutadores/{res.Valor!.Id}", res.Valor);
    }

    [HttpGet("invitaciones")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}", Policy = PoliticasAutorizacion.GestionEquipoEmpresa)]
    [ProducesResponseType<IReadOnlyList<InvitacionReclutadorDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarInvitaciones(CancellationToken ct) =>
        Ok(await servicio.ListarInvitacionesAsync(ct));

    [HttpPost("invitaciones")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}", Policy = PoliticasAutorizacion.GestionEquipoEmpresa)]
    [ProducesResponseType<InvitacionReclutadorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CrearInvitacion(CrearInvitacionReclutadorRequest req, CancellationToken ct)
    {
        var res = await servicio.CrearInvitacionAsync(req, ct);
        if (!res.Exito) return ResponderError(res);
        return Created($"/api/reclutadores/invitaciones/{res.Valor!.Id}", res.Valor);
    }

    [HttpPatch("invitaciones/{id:guid}/revocar")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}", Policy = PoliticasAutorizacion.GestionEquipoEmpresa)]
    [ProducesResponseType<InvitacionReclutadorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevocarInvitacion(Guid id, CancellationToken ct)
    {
        var res = await servicio.RevocarInvitacionAsync(id, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpGet("invitaciones/mias")]
    [Authorize(Roles = Roles.Reclutador)]
    [ProducesResponseType<IReadOnlyList<InvitacionReclutadorDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarMisInvitaciones(CancellationToken ct) =>
        Ok(await servicio.ListarMisInvitacionesAsync(ct));

    [HttpPost("invitaciones/aceptar")]
    [Authorize(Roles = Roles.Reclutador)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AceptarInvitacion(AceptarInvitacionRequest req, CancellationToken ct)
    {
        var res = await servicio.AceptarInvitacionAsync(req, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPost("invitaciones/{id:guid}/rechazar")]
    [Authorize(Roles = Roles.Reclutador)]
    [ProducesResponseType<InvitacionReclutadorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RechazarInvitacion(Guid id, CancellationToken ct)
    {
        var res = await servicio.RechazarInvitacionAsync(id, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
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
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}", Policy = PoliticasAutorizacion.GestionEquipoEmpresa)]
    [ProducesResponseType<ReclutadorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Editar(Guid id, EditarReclutadorRequest req, CancellationToken ct)
    {
        var res = await servicio.EditarReclutadorAsync(id, req, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPatch("{id:guid}/estado")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}", Policy = PoliticasAutorizacion.GestionEquipoEmpresa)]
    [ProducesResponseType<ReclutadorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(Guid id, CambiarEstadoReclutadorRequest req, CancellationToken ct)
    {
        var res = await servicio.CambiarEstadoReclutadorAsync(id, req.Activo, ct);
        return res.Exito ? Ok(res.Valor) : ResponderError(res);
    }

    [HttpPatch("{id:guid}/rol")]
    [Authorize(Roles = $"{Roles.Administrador},{Roles.Empresa},{Roles.Reclutador}", Policy = PoliticasAutorizacion.GestionEquipoEmpresa)]
    [ProducesResponseType<ReclutadorDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarRol(Guid id, CambiarRolReclutadorRequest req, CancellationToken ct)
    {
        var res = await servicio.CambiarRolReclutadorAsync(id, req.RolEnEmpresa, ct);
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
