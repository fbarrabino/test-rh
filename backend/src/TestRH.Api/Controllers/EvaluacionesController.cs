using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using TestRH.Application.Psicometria;
using TestRH.Domain;

namespace TestRH.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class EvaluacionesController(EvaluacionService servicio) : ControllerBase
{
    // ---------- Gestión por Reclutador / Empresa / Administrador ----------

    [Authorize(Roles = $"{Roles.Reclutador},{Roles.Administrador},{Roles.Empresa}")]
    [HttpGet("evaluaciones")]
    [ProducesResponseType<IReadOnlyList<EvaluacionResumenReclutadorDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarEvaluaciones([FromQuery] Guid? candidatoId = null, CancellationToken ct = default)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();
        return Ok(await servicio.ListarParaReclutadorAsync(usuarioId, User.IsInRole(Roles.Administrador), ct, candidatoId));
    }

    [Authorize(Roles = $"{Roles.Reclutador},{Roles.Administrador}")]
    [HttpPost("evaluaciones")]
    [ProducesResponseType<EvaluacionResumenReclutadorDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Asignar(AsignarEvaluacionRequest req, CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();

        // Postulación inexistente, de otro candidato o de otra empresa: 404 (ADR 0005).
        var resultado = await servicio.AsignarAsync(usuarioId, User.IsInRole(Roles.Administrador), req, ct);
        if (resultado is null) return NotFound();
        if (!resultado.Exito) return Errores(resultado.Errores);

        return Created("/api/evaluaciones", resultado.Valor);
    }

    /// <summary>Resultados de validez (RF-07). Solo Reclutador (sus evaluaciones) y Administrador; nunca el candidato.</summary>
    [Authorize(Roles = $"{Roles.Reclutador},{Roles.Administrador}")]
    [HttpGet("evaluaciones/{id:guid}/validez")]
    [ProducesResponseType<ValidezEvaluacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerValidez(Guid id, CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();

        var dto = await servicio.ObtenerValidezAsync(usuarioId, User.IsInRole(Roles.Administrador), id, ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>Contraste del perfil calculado contra el requerido del puesto (RF-06). Se calcula, no se guarda.</summary>
    [Authorize(Roles = $"{Roles.Reclutador},{Roles.Administrador},{Roles.Empresa}")]
    [HttpGet("evaluaciones/{id:guid}/perfil")]
    [ProducesResponseType<PerfilEvaluacionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ObtenerPerfil(Guid id, CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();

        var (perfil, noCorregida) = await servicio.ObtenerPerfilAsync(usuarioId, User.IsInRole(Roles.Administrador), id, ct);
        if (noCorregida) return Conflict();
        return perfil is null ? NotFound() : Ok(perfil);
    }

    // ---------- Rendición por Candidato ----------

    [Authorize(Roles = Roles.Candidato)]
    [HttpGet("mis-evaluaciones")]
    [ProducesResponseType<IReadOnlyList<EvaluacionCandidatoResumenDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListarMisEvaluaciones(CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();
        return Ok(await servicio.ListarMisEvaluacionesAsync(usuarioId, ct));
    }

    [Authorize(Roles = Roles.Candidato)]
    [HttpPost("mis-evaluaciones/desbloquear")]
    [ProducesResponseType<EvaluacionCandidatoResumenDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DesbloquearPorCodigo(DesbloquearEvaluacionRequest req, CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();

        var resultado = await servicio.DesbloquearPorCodigoAsync(usuarioId, req.Codigo, ct);
        if (!resultado.Exito) return Errores(resultado.Errores);

        return Created($"/api/mis-evaluaciones/{resultado.Valor!.Id}", resultado.Valor);
    }

    [Authorize(Roles = Roles.Candidato)]
    [HttpGet("mis-evaluaciones/{id:guid}")]
    [ProducesResponseType<EvaluacionParaRendirDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerMiEvaluacion(Guid id, CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();

        var dto = await servicio.ObtenerParaRendirAsync(usuarioId, id, ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    [Authorize(Roles = Roles.Candidato)]
    [HttpPost("mis-evaluaciones/{id:guid}/iniciar")]
    [ProducesResponseType<EvaluacionParaRendirDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Iniciar(Guid id, IniciarEvaluacionRequest req, CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();

        var resultado = await servicio.IniciarAsync(usuarioId, id, req, ct);
        if (resultado is null) return NotFound();
        if (!resultado.Exito) return Errores(resultado.Errores);

        return Ok(resultado.Valor);
    }

    [Authorize(Roles = Roles.Candidato)]
    [HttpPut("mis-evaluaciones/{id:guid}/respuestas")]
    [ProducesResponseType<RespuestaGuardadaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GuardarRespuesta(Guid id, GuardarRespuestaRequest req, CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();

        var resultado = await servicio.GuardarRespuestaAsync(usuarioId, id, req, ct);
        if (resultado is null) return NotFound();
        if (!resultado.Exito) return Errores(resultado.Errores);

        return Ok(resultado.Valor);
    }

    [Authorize(Roles = Roles.Candidato)]
    [HttpPost("mis-evaluaciones/{id:guid}/enviar")]
    [ProducesResponseType<EvaluacionCandidatoResumenDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Enviar(Guid id, CancellationToken ct)
    {
        if (!TryUsuarioId(out var usuarioId)) return Unauthorized();

        var resultado = await servicio.EnviarYCorregirAsync(usuarioId, id, ct);
        if (resultado is null) return NotFound();
        if (!resultado.Exito) return Errores(resultado.Errores);

        return Ok(resultado.Valor);
    }

    private bool TryUsuarioId(out Guid usuarioId) =>
        Guid.TryParse(User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out usuarioId);

    private ActionResult Errores(IEnumerable<string> errores)
    {
        foreach (var e in errores) ModelState.AddModelError(string.Empty, e);
        return ValidationProblem(ModelState);
    }
}
