using Microsoft.EntityFrameworkCore;
using TestRH.Application.Gestion;
using TestRH.Domain.Gestion;
using TestRH.Domain.Psicometria;

namespace TestRH.Infrastructure.Persistence;

public sealed class GestionRepositorio(AppDbContext db) : IGestionRepositorio
{
    public async Task<PaginadoDto<EmpresaDto>> ListarEmpresasAsync(int page, int pageSize, bool incluirInactivas, CancellationToken ct = default)
    {
        var query = db.Empresas.AsNoTracking().AsQueryable();
        if (!incluirInactivas) query = query.Where(e => e.Activa);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(e => e.RazonSocial)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EmpresaDto(e.Id, e.RazonSocial, e.Cuit, e.Activa, e.FechaAlta, e.UsuarioId))
            .ToListAsync(ct);

        return new PaginadoDto<EmpresaDto>(items, total, page, pageSize);
    }

    public Task<Empresa?> ObtenerEmpresaAsync(Guid id, CancellationToken ct = default) =>
        db.Empresas.FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<bool> ExisteCuitEmpresaAsync(string cuitNormalizado, Guid? excluirId = null, CancellationToken ct = default) =>
        db.Empresas.AnyAsync(e => e.Cuit == cuitNormalizado && (excluirId == null || e.Id != excluirId.Value), ct);

    public Task AgregarEmpresaAsync(Empresa empresa, CancellationToken ct = default)
    {
        db.Empresas.Add(empresa);
        return Task.CompletedTask;
    }

    public async Task<PaginadoDto<ReclutadorDto>> ListarReclutadoresAsync(
        Guid? empresaIdFiltro,
        int page,
        int pageSize,
        bool incluirInactivos,
        CancellationToken ct = default)
    {
        var query = from r in db.Reclutadores.AsNoTracking()
                    join e in db.Empresas.AsNoTracking() on r.EmpresaId equals e.Id
                    join u in db.Users.AsNoTracking() on r.UsuarioId equals u.Id
                    select new { r, e, u };

        if (empresaIdFiltro is { } empId)
            query = query.Where(x => x.r.EmpresaId == empId);

        if (!incluirInactivos)
            query = query.Where(x => x.r.Activo);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.r.Apellido)
            .ThenBy(x => x.r.Nombre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ReclutadorDto(
                x.r.Id,
                x.r.EmpresaId,
                x.e.RazonSocial,
                x.r.Nombre,
                x.r.Apellido,
                x.u.Email ?? "",
                x.r.Activo))
            .ToListAsync(ct);

        return new PaginadoDto<ReclutadorDto>(items, total, page, pageSize);
    }

    public Task<Reclutador?> ObtenerReclutadorAsync(Guid id, CancellationToken ct = default) =>
        db.Reclutadores.FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<Reclutador?> ObtenerReclutadorPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default) =>
        db.Reclutadores.FirstOrDefaultAsync(r => r.UsuarioId == usuarioId, ct);

    public async Task<ReclutadorDto?> ObtenerReclutadorDtoAsync(Guid id, CancellationToken ct = default) =>
        await (from r in db.Reclutadores.AsNoTracking()
               join e in db.Empresas.AsNoTracking() on r.EmpresaId equals e.Id
               join u in db.Users.AsNoTracking() on r.UsuarioId equals u.Id
               where r.Id == id
               select new ReclutadorDto(
                   r.Id,
                   r.EmpresaId,
                   e.RazonSocial,
                   r.Nombre,
                   r.Apellido,
                   u.Email ?? "",
                   r.Activo))
            .FirstOrDefaultAsync(ct);

    public Task AgregarReclutadorAsync(Reclutador reclutador, CancellationToken ct = default)
    {
        db.Reclutadores.Add(reclutador);
        return Task.CompletedTask;
    }

    public async Task<PaginadoDto<CandidatoDto>> ListarCandidatosAsync(
        Guid? empresaIdReclutador,
        Guid? reclutadorIdActual,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = from c in db.Candidatos.AsNoTracking()
                    join u in db.Users.AsNoTracking() on c.UsuarioId equals u.Id
                    where !c.Anonimizado
                    select new { c, u };

        if (empresaIdReclutador is { } empId && empId != Guid.Empty)
        {
            var reclutadoresDeEmpresa = db.Reclutadores.AsNoTracking()
                .Where(r => r.EmpresaId == empId)
                .Select(r => r.Id);
            var usuariosReclutadoresEmpresa = db.Reclutadores.AsNoTracking()
                .Where(r => r.EmpresaId == empId)
                .Select(r => r.UsuarioId);

            query = query.Where(x => db.Postulaciones.AsNoTracking().Any(p =>
                p.CandidatoId == x.c.Id &&
                (reclutadoresDeEmpresa.Contains(p.ReclutadorId) || usuariosReclutadoresEmpresa.Contains(p.ReclutadorId))));
        }
        else if (reclutadorIdActual is { } recId && recId != Guid.Empty)
        {
            query = query.Where(x => db.Postulaciones.AsNoTracking().Any(p =>
                p.CandidatoId == x.c.Id && p.ReclutadorId == recId));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.c.Apellido)
            .ThenBy(x => x.c.Nombre)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new CandidatoDto(
                x.c.Id,
                x.c.UsuarioId,
                x.u.Email ?? "",
                x.c.Nombre,
                x.c.Apellido,
                x.c.TipoDocumento,
                x.c.NumeroDocumento,
                x.c.Telefono,
                x.c.Anonimizado))
            .ToListAsync(ct);

        return new PaginadoDto<CandidatoDto>(items, total, page, pageSize);
    }

    public Task<Candidato?> ObtenerCandidatoAsync(Guid id, CancellationToken ct = default) =>
        db.Candidatos.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<Candidato?> ObtenerCandidatoPorDocumentoAsync(string tipoDocumento, string numeroDocumento, CancellationToken ct = default) =>
        db.Candidatos.FirstOrDefaultAsync(c =>
            !c.Anonimizado &&
            c.TipoDocumento == tipoDocumento &&
            c.NumeroDocumento == numeroDocumento, ct);

    public Task<bool> ExisteDocumentoCandidatoAsync(string tipoDocumento, string numeroDocumento, Guid? excluirId = null, CancellationToken ct = default) =>
        db.Candidatos.AnyAsync(c =>
            !c.Anonimizado &&
            c.TipoDocumento == tipoDocumento &&
            c.NumeroDocumento == numeroDocumento &&
            (excluirId == null || c.Id != excluirId.Value), ct);

    public async Task<CandidatoDto?> ObtenerCandidatoDtoAsync(Guid id, CancellationToken ct = default) =>
        await (from c in db.Candidatos.AsNoTracking()
               join u in db.Users.AsNoTracking() on c.UsuarioId equals u.Id
               where c.Id == id
               select new CandidatoDto(
                   c.Id,
                   c.UsuarioId,
                   u.Email ?? "",
                   c.Nombre,
                   c.Apellido,
                   c.TipoDocumento,
                   c.NumeroDocumento,
                   c.Telefono,
                   c.Anonimizado))
            .FirstOrDefaultAsync(ct);

    public async Task<bool> CandidatoTienePostulacionEnEmpresaAsync(
        Guid candidatoId,
        Guid empresaId,
        Guid? reclutadorIdActual,
        CancellationToken ct = default)
    {
        if (empresaId != Guid.Empty)
        {
            var reclutadoresEmpresa = await db.Reclutadores.AsNoTracking()
                .Where(r => r.EmpresaId == empresaId)
                .Select(r => new { r.Id, r.UsuarioId })
                .ToListAsync(ct);

            var idsValidos = reclutadoresEmpresa.SelectMany(r => new[] { r.Id, r.UsuarioId }).ToHashSet();
            if (reclutadorIdActual is { } actual) idsValidos.Add(actual);

            return await db.Postulaciones.AsNoTracking()
                .AnyAsync(p => p.CandidatoId == candidatoId && idsValidos.Contains(p.ReclutadorId), ct);
        }

        if (reclutadorIdActual is { } recId && recId != Guid.Empty)
        {
            return await db.Postulaciones.AsNoTracking()
                .AnyAsync(p => p.CandidatoId == candidatoId && p.ReclutadorId == recId, ct);
        }

        return false;
    }

    public Task AgregarCandidatoAsync(Candidato candidato, CancellationToken ct = default)
    {
        db.Candidatos.Add(candidato);
        return Task.CompletedTask;
    }

    public async Task AsegurarVinculoCandidatoEmpresaAsync(
        Guid candidatoId,
        Guid reclutadorId,
        Guid? puestoId,
        DateTime fechaUtc,
        CancellationToken ct = default)
    {
        var puestoEfectivo = puestoId is { } pid && pid != Guid.Empty ? pid : Bateria.PuestoGeneralId;
        var existente = await db.Postulaciones
            .FirstOrDefaultAsync(p => p.CandidatoId == candidatoId && p.PuestoId == puestoEfectivo, ct);

        if (existente is null)
        {
            db.Postulaciones.Add(Postulacion.Crear(puestoEfectivo, candidatoId, reclutadorId, fechaUtc));
        }
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);
}
