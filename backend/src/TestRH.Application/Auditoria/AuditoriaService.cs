using TestRH.Application.Auth;
using TestRH.Domain.Auditoria;

namespace TestRH.Application.Auditoria;

public sealed record EntradaAuditoriaDto(
    Guid Id,
    Guid? UsuarioId,
    DateTime FechaHora,
    string Accion,
    string Entidad,
    Guid EntidadId,
    string Detalle);

public sealed record FiltroAuditoriaDto(
    int Page = 1,
    int PageSize = 20,
    string? Entidad = null,
    Guid? UsuarioId = null,
    DateTime? Desde = null,
    DateTime? Hasta = null);

public sealed record PaginadoAuditoriaDto(
    IReadOnlyList<EntradaAuditoriaDto> Items,
    int Total,
    int Page,
    int PageSize);

/// <summary>
/// Repositorio de solo inserción y consulta para <see cref="BitacoraAuditoria"/> (RF-13).
/// No expone operaciones de modificación ni de eliminación.
/// </summary>
public interface IAuditoriaRepositorio
{
    Task InsertarAsync(BitacoraAuditoria entrada, CancellationToken ct = default);
    Task<PaginadoAuditoriaDto> ConsultarAsync(FiltroAuditoriaDto filtro, CancellationToken ct = default);
}

public sealed class AuditoriaService(
    IAuditoriaRepositorio repo,
    ICurrentUser currentUser,
    TimeProvider reloj) : IAuditoriaRegistro
{
    public Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default)
    {
        var entrada = BitacoraAuditoria.Crear(
            currentUser.UsuarioId,
            reloj.GetUtcNow().UtcDateTime,
            accion,
            entidad,
            entidadId,
            detalle);

        return repo.InsertarAsync(entrada, ct);
    }

    public Task<PaginadoAuditoriaDto> ConsultarAsync(FiltroAuditoriaDto filtro, CancellationToken ct = default)
    {
        var page = filtro.Page < 1 ? 1 : filtro.Page;
        var pageSize = filtro.PageSize is < 1 or > 100 ? 20 : filtro.PageSize;
        return repo.ConsultarAsync(filtro with { Page = page, PageSize = pageSize }, ct);
    }
}
