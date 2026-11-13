using Microsoft.EntityFrameworkCore;
using TestRH.Application.Auditoria;
using TestRH.Domain.Auditoria;

namespace TestRH.Infrastructure.Persistence;

public sealed class AuditoriaRepositorio(AppDbContext db) : IAuditoriaRepositorio
{
    public async Task InsertarAsync(BitacoraAuditoria entrada, CancellationToken ct = default)
    {
        db.BitacorasAuditoria.Add(entrada);
        if (!db.EnUnidadDeTrabajo && db.Database.CurrentTransaction is null)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<PaginadoAuditoriaDto> ConsultarAsync(FiltroAuditoriaDto filtro, CancellationToken ct = default)
    {
        var query = db.BitacorasAuditoria.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Entidad))
        {
            var entidad = filtro.Entidad.Trim();
            query = query.Where(b => b.Entidad == entidad);
        }

        if (filtro.UsuarioId is { } usuarioId)
        {
            query = query.Where(b => b.UsuarioId == usuarioId);
        }

        if (filtro.Desde is { } desde)
        {
            query = query.Where(b => b.FechaHora >= desde);
        }

        if (filtro.Hasta is { } hasta)
        {
            query = query.Where(b => b.FechaHora <= hasta);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(b => b.FechaHora)
            .ThenByDescending(b => b.Id)
            .Skip((filtro.Page - 1) * filtro.PageSize)
            .Take(filtro.PageSize)
            .Select(b => new EntradaAuditoriaDto(
                b.Id,
                b.UsuarioId,
                b.FechaHora,
                b.Accion,
                b.Entidad,
                b.EntidadId,
                b.Detalle))
            .ToListAsync(ct);

        return new PaginadoAuditoriaDto(items, total, filtro.Page, filtro.PageSize);
    }
}
