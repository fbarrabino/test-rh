using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using TestRH.Application.Gestion;
using TestRH.Application.IA;
using TestRH.Domain;
using TestRH.Domain.Especificaciones;
using TestRH.Domain.Gestion;
using TestRH.Domain.Psicometria;

namespace TestRH.Infrastructure.Persistence;

public sealed class GestionRepositorio(AppDbContext db) : IGestionRepositorio
{
    public async Task<PaginadoDto<EmpresaDto>> ListarEmpresasAsync(
        int page,
        int pageSize,
        bool incluirInactivas,
        string? busqueda = null,
        CancellationToken ct = default)
    {
        var query = db.Empresas.AsNoTracking().AsQueryable();
        if (!incluirInactivas) query = query.Where(e => e.Activa);
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var termino = busqueda.Trim().ToLower();
            query = query.Where(e =>
                e.RazonSocial.ToLower().Contains(termino) ||
                e.Cuit.ToLower().Contains(termino));
        }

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
        string? busqueda = null,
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

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var termino = busqueda.Trim().ToLower();
            query = query.Where(x =>
                x.r.Nombre.ToLower().Contains(termino) ||
                x.r.Apellido.ToLower().Contains(termino) ||
                (x.u.Email ?? "").ToLower().Contains(termino) ||
                x.e.RazonSocial.ToLower().Contains(termino));
        }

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
                x.r.Activo,
                x.r.RolEnEmpresa))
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
                   r.Activo,
                   r.RolEnEmpresa))
            .FirstOrDefaultAsync(ct);

    public Task AgregarReclutadorAsync(Reclutador reclutador, CancellationToken ct = default)
    {
        db.Reclutadores.Add(reclutador);
        return Task.CompletedTask;
    }

    public Task<int> ContarDuenosActivosEmpresaAsync(
        Guid empresaId,
        Guid? excluirReclutadorId = null,
        CancellationToken ct = default) =>
        db.Reclutadores.AsNoTracking().CountAsync(r =>
            r.EmpresaId == empresaId
            && r.Activo
            && r.RolEnEmpresa == RolesEnEmpresa.Dueno
            && (excluirReclutadorId == null || r.Id != excluirReclutadorId.Value), ct);

    public async Task<PaginadoDto<ReclutadorIndependienteDto>> ListarReclutadoresIndependientesAsync(
        int page,
        int pageSize,
        string? busqueda = null,
        CancellationToken ct = default)
    {
        var query = from u in db.Users.AsNoTracking()
                    join ur in db.UserRoles.AsNoTracking() on u.Id equals ur.UserId
                    join rol in db.Roles.AsNoTracking() on ur.RoleId equals rol.Id
                    where rol.Name == Roles.Reclutador
                          && !db.Reclutadores.Any(r => r.UsuarioId == u.Id)
                    select new
                    {
                        u.Id,
                        Email = u.Email ?? "",
                        Nombre = db.UserClaims
                            .Where(c => c.UserId == u.Id && c.ClaimType == JwtRegisteredClaimNames.GivenName)
                            .Select(c => c.ClaimValue)
                            .FirstOrDefault() ?? "",
                        Apellido = db.UserClaims
                            .Where(c => c.UserId == u.Id && c.ClaimType == JwtRegisteredClaimNames.FamilyName)
                            .Select(c => c.ClaimValue)
                            .FirstOrDefault() ?? "",
                    };

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var termino = busqueda.Trim().ToLower();
            query = query.Where(x =>
                x.Email.ToLower().Contains(termino) ||
                x.Nombre.ToLower().Contains(termino) ||
                x.Apellido.ToLower().Contains(termino));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.Apellido)
            .ThenBy(x => x.Nombre)
            .ThenBy(x => x.Email)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ReclutadorIndependienteDto(x.Id, x.Email, x.Nombre, x.Apellido))
            .ToListAsync(ct);

        return new PaginadoDto<ReclutadorIndependienteDto>(items, total, page, pageSize);
    }

    public async Task<UsuarioReclutadorParaVincular?> ObtenerUsuarioReclutadorParaVincularAsync(
        Guid usuarioId,
        CancellationToken ct = default)
    {
        var dato = await (from u in db.Users.AsNoTracking()
                          where u.Id == usuarioId
                          select new
                          {
                              u.Id,
                              Email = u.Email ?? "",
                              EsReclutador = (from ur in db.UserRoles
                                              join rol in db.Roles on ur.RoleId equals rol.Id
                                              where ur.UserId == u.Id && rol.Name == Roles.Reclutador
                                              select rol.Id).Any(),
                              YaTieneReclutador = db.Reclutadores.Any(r => r.UsuarioId == u.Id),
                              Nombre = db.UserClaims
                                  .Where(c => c.UserId == u.Id && c.ClaimType == JwtRegisteredClaimNames.GivenName)
                                  .Select(c => c.ClaimValue)
                                  .FirstOrDefault() ?? "",
                              Apellido = db.UserClaims
                                  .Where(c => c.UserId == u.Id && c.ClaimType == JwtRegisteredClaimNames.FamilyName)
                                  .Select(c => c.ClaimValue)
                                  .FirstOrDefault() ?? "",
                              Bloqueado = u.LockoutEnabled && u.LockoutEnd != null && u.LockoutEnd > DateTimeOffset.UtcNow,
                          }).FirstOrDefaultAsync(ct);

        if (dato is null || !dato.EsReclutador)
            return null;

        return new UsuarioReclutadorParaVincular(
            dato.Id,
            dato.Email,
            string.IsNullOrWhiteSpace(dato.Nombre) ? dato.Email : dato.Nombre,
            string.IsNullOrWhiteSpace(dato.Apellido) ? "Independiente" : dato.Apellido,
            dato.YaTieneReclutador,
            dato.Bloqueado);
    }

    // ---------- Invitaciones a reclutadores ----------

    public async Task<IReadOnlyList<InvitacionReclutadorDto>> ListarInvitacionesAsync(
        Guid? empresaIdFiltro,
        DateTime ahoraUtc,
        CancellationToken ct = default)
    {
        var filas = await (from i in db.InvitacionesReclutador.AsNoTracking()
                           join e in db.Empresas.AsNoTracking() on i.EmpresaId equals e.Id
                           where empresaIdFiltro == null || i.EmpresaId == empresaIdFiltro
                           orderby i.FechaCreacionUtc descending
                           select new { Inv = i, EmpresaRazonSocial = e.RazonSocial })
            .ToListAsync(ct);

        return filas.Select(f => AInvitacionDto(f.Inv, f.EmpresaRazonSocial, ahoraUtc)).ToList();
    }

    public async Task<IReadOnlyList<InvitacionReclutadorDto>> ListarInvitacionesPendientesPorEmailAsync(
        string email,
        DateTime ahoraUtc,
        CancellationToken ct = default)
    {
        var emailMin = email.Trim().ToLowerInvariant();
        var filas = await (from i in db.InvitacionesReclutador.AsNoTracking()
                           join e in db.Empresas.AsNoTracking() on i.EmpresaId equals e.Id
                           where i.Email.ToLower() == emailMin
                                 && i.Estado == EstadosInvitacion.Pendiente
                                 && i.FechaExpiracionUtc > ahoraUtc
                                 && e.Activa
                           orderby i.FechaCreacionUtc descending
                           select new { Inv = i, EmpresaRazonSocial = e.RazonSocial })
            .ToListAsync(ct);

        return filas.Select(f => AInvitacionDto(f.Inv, f.EmpresaRazonSocial, ahoraUtc)).ToList();
    }

    public Task<InvitacionReclutador?> ObtenerInvitacionAsync(Guid id, CancellationToken ct = default) =>
        db.InvitacionesReclutador.FirstOrDefaultAsync(i => i.Id == id, ct);

    public Task<InvitacionReclutador?> ObtenerInvitacionPorCodigoAsync(string codigoNormalizado, CancellationToken ct = default)
    {
        var codigo = InvitacionReclutador.NormalizarCodigo(codigoNormalizado);
        return db.InvitacionesReclutador.FirstOrDefaultAsync(i => i.Codigo == codigo, ct);
    }

    public Task<bool> ExisteInvitacionPendienteAsync(
        Guid empresaId,
        string emailNormalizado,
        DateTime ahoraUtc,
        CancellationToken ct = default)
    {
        var emailMin = emailNormalizado.Trim().ToLowerInvariant();
        return db.InvitacionesReclutador.AnyAsync(i =>
            i.EmpresaId == empresaId
            && i.Email.ToLower() == emailMin
            && i.Estado == EstadosInvitacion.Pendiente
            && i.FechaExpiracionUtc > ahoraUtc, ct);
    }

    public Task<bool> ExisteReclutadorConEmailAsync(string emailNormalizado, CancellationToken ct = default)
    {
        var emailMin = emailNormalizado.Trim().ToLowerInvariant();
        return (from r in db.Reclutadores.AsNoTracking()
                join u in db.Users.AsNoTracking() on r.UsuarioId equals u.Id
                where (u.Email ?? "").ToLower() == emailMin
                select r.Id).AnyAsync(ct);
    }

    public Task AgregarInvitacionAsync(InvitacionReclutador invitacion, CancellationToken ct = default)
    {
        db.InvitacionesReclutador.Add(invitacion);
        return Task.CompletedTask;
    }

    private static InvitacionReclutadorDto AInvitacionDto(
        InvitacionReclutador inv,
        string empresaRazonSocial,
        DateTime ahoraUtc) =>
        new(
            inv.Id,
            inv.EmpresaId,
            empresaRazonSocial,
            inv.Email,
            inv.NombreSugerido,
            inv.ApellidoSugerido,
            inv.Codigo,
            inv.CalcularEstadoEfectivo(ahoraUtc),
            inv.FechaCreacionUtc,
            inv.FechaExpiracionUtc,
            inv.RolEnEmpresa);

    // ---------- Puestos y Perfil Requerido (GES-03) ----------

    public async Task<PaginadoDto<PuestoDto>> ListarPuestosAsync(
        Guid? empresaIdFiltro,
        int page,
        int pageSize,
        bool incluirInactivos,
        string? busqueda = null,
        CancellationToken ct = default)
    {
        var query = from p in db.Puestos.AsNoTracking()
                    join e in db.Empresas.AsNoTracking() on p.EmpresaId equals e.Id
                    select new { p, e };

        if (empresaIdFiltro is { } empId)
            query = query.Where(x => x.p.EmpresaId == empId);

        if (!incluirInactivos)
            query = query.Where(x => x.p.Activo);

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var termino = busqueda.Trim().ToLower();
            query = query.Where(x =>
                x.p.Titulo.ToLower().Contains(termino) ||
                x.p.Descripcion.ToLower().Contains(termino) ||
                x.e.RazonSocial.ToLower().Contains(termino));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.p.Titulo)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new PuestoDto(
                x.p.Id,
                x.p.EmpresaId,
                x.e.RazonSocial,
                x.p.Titulo,
                x.p.Descripcion,
                x.p.Activo,
                db.PuestosDimensiones.AsNoTracking().Count(d => d.PuestoId == x.p.Id)))
            .ToListAsync(ct);

        return new PaginadoDto<PuestoDto>(items, total, page, pageSize);
    }

    public Task<Puesto?> ObtenerPuestoConPerfilAsync(Guid id, CancellationToken ct = default) =>
        db.Puestos
            .Include(p => p.Dimensiones)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<PuestoDto?> ObtenerPuestoDtoAsync(Guid id, CancellationToken ct = default) =>
        await (from p in db.Puestos.AsNoTracking()
               join e in db.Empresas.AsNoTracking() on p.EmpresaId equals e.Id
               where p.Id == id
               select new PuestoDto(
                   p.Id,
                   p.EmpresaId,
                   e.RazonSocial,
                   p.Titulo,
                   p.Descripcion,
                   p.Activo,
                   db.PuestosDimensiones.AsNoTracking().Count(d => d.PuestoId == p.Id)))
            .FirstOrDefaultAsync(ct);

    public Task<bool> PuestoTienePostulacionesAsync(Guid puestoId, CancellationToken ct = default) =>
        db.Postulaciones.AsNoTracking().AnyAsync(p => p.PuestoId == puestoId, ct);

    public Task AgregarPuestoAsync(Puesto puesto, CancellationToken ct = default)
    {
        db.Puestos.Add(puesto);
        return Task.CompletedTask;
    }

    public Task EliminarPuestoAsync(Puesto puesto, CancellationToken ct = default)
    {
        db.Puestos.Remove(puesto);
        return Task.CompletedTask;
    }

    public async Task ReemplazarPerfilPuestoAsync(
        Puesto puesto,
        IReadOnlyList<(string InstrumentoCodigo, string DimensionCodigo, decimal ValorMin, decimal ValorMax)> nuevasDimensiones,
        CancellationToken ct = default)
    {
        var actuales = await db.PuestosDimensiones.Where(d => d.PuestoId == puesto.Id).ToListAsync(ct);
        db.PuestosDimensiones.RemoveRange(actuales);
        puesto.ReemplazarPerfil(nuevasDimensiones);
    }

    public async Task<IReadOnlyList<PuestoDimensionDto>> ObtenerPerfilPuestoAsync(Guid puestoId, CancellationToken ct = default) =>
        await db.PuestosDimensiones.AsNoTracking()
            .Where(d => d.PuestoId == puestoId)
            .OrderBy(d => d.InstrumentoCodigo)
            .ThenBy(d => d.DimensionCodigo)
            .Select(d => new PuestoDimensionDto(d.InstrumentoCodigo, d.DimensionCodigo, d.ValorMin, d.ValorMax))
            .ToListAsync(ct);

    public async Task<PostulacionLecturaDto?> ObtenerPostulacionLecturaAsync(Guid postulacionId, CancellationToken ct = default)
    {
        var post = await db.Postulaciones.AsNoTracking().FirstOrDefaultAsync(p => p.Id == postulacionId, ct);
        if (post is null) return null;

        var empresaId = await db.Puestos.AsNoTracking()
            .Where(p => p.Id == post.PuestoId)
            .Select(p => (Guid?)p.EmpresaId)
            .FirstOrDefaultAsync(ct);

        if (empresaId is null)
        {
            empresaId = await db.Reclutadores.AsNoTracking()
                .Where(r => r.Id == post.ReclutadorId || r.UsuarioId == post.ReclutadorId)
                .Select(r => (Guid?)r.EmpresaId)
                .FirstOrDefaultAsync(ct);
        }

        return new PostulacionLecturaDto(
            post.Id,
            post.PuestoId,
            empresaId,
            post.CandidatoId,
            post.ReclutadorId,
            post.Estado);
    }

    public async Task<PuestoLecturaDto?> ObtenerPuestoLecturaAsync(Guid puestoId, CancellationToken ct = default) =>
        await db.Puestos.AsNoTracking()
            .Where(p => p.Id == puestoId)
            .Select(p => new PuestoLecturaDto(p.Id, p.EmpresaId, p.Activo))
            .FirstOrDefaultAsync(ct);

    // ---------- Postulaciones (GES-04) ----------

    public async Task<PaginadoDto<PostulacionDto>> ListarPostulacionesAsync(
        Guid? empresaIdFiltro,
        Guid? reclutadorIdFiltro,
        Guid? candidatoIdFiltro,
        Guid? puestoIdFiltro,
        string? estadoFiltro,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = from post in db.Postulaciones.AsNoTracking()
                    join puesto in db.Puestos.AsNoTracking() on post.PuestoId equals puesto.Id into puestoJoin
                    from puesto in puestoJoin.DefaultIfEmpty()
                    join emp in db.Empresas.AsNoTracking() on puesto.EmpresaId equals emp.Id into empJoin
                    from emp in empJoin.DefaultIfEmpty()
                    join cand in db.Candidatos.AsNoTracking() on post.CandidatoId equals cand.Id
                    join u in db.Users.AsNoTracking() on cand.UsuarioId equals u.Id
                    select new { post, puesto, emp, cand, u };

        if (empresaIdFiltro is { } empId && empId != Guid.Empty)
        {
            var reclutadoresEmpresa = db.Reclutadores.AsNoTracking()
                .Where(r => r.EmpresaId == empId)
                .Select(r => r.Id);
            var usuariosReclutadoresEmpresa = db.Reclutadores.AsNoTracking()
                .Where(r => r.EmpresaId == empId)
                .Select(r => r.UsuarioId);

            query = query.Where(x =>
                (x.puesto != null && x.puesto.EmpresaId == empId) ||
                reclutadoresEmpresa.Contains(x.post.ReclutadorId) ||
                usuariosReclutadoresEmpresa.Contains(x.post.ReclutadorId));
        }
        else if (reclutadorIdFiltro is { } recId && recId != Guid.Empty)
        {
            query = query.Where(x =>
                x.post.ReclutadorId == recId ||
                (x.puesto == null &&
                    (x.post.ReclutadorId == x.cand.UsuarioId ||
                     db.Evaluaciones.Any(ev => ev.PostulacionId == x.post.Id && ev.Autodesbloqueada))));
        }

        if (candidatoIdFiltro is { } candId && candId != Guid.Empty)
            query = query.Where(x => x.post.CandidatoId == candId);

        if (puestoIdFiltro is { } pid && pid != Guid.Empty)
            query = query.Where(x => x.post.PuestoId == pid);

        if (!string.IsNullOrWhiteSpace(estadoFiltro))
        {
            var est = estadoFiltro.Trim();
            query = query.Where(x => x.post.Estado == est);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.post.FechaAlta)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new PostulacionDto(
                x.post.Id,
                x.post.PuestoId,
                x.puesto != null ? x.puesto.Titulo : "Puesto general",
                x.puesto != null ? x.puesto.EmpresaId : Guid.Empty,
                x.emp != null ? x.emp.RazonSocial : "",
                x.post.CandidatoId,
                x.cand.Nombre ?? "Anonimizado",
                x.cand.Apellido ?? "",
                x.u.Email ?? "",
                x.post.ReclutadorId,
                x.post.Estado,
                x.post.FechaAlta))
            .ToListAsync(ct);

        return new PaginadoDto<PostulacionDto>(items, total, page, pageSize);
    }

    public Task<Postulacion?> ObtenerPostulacionEntidadAsync(Guid id, CancellationToken ct = default) =>
        db.Postulaciones.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<PostulacionDto?> ObtenerPostulacionDtoAsync(Guid id, CancellationToken ct = default) =>
        await (from post in db.Postulaciones.AsNoTracking()
               join puesto in db.Puestos.AsNoTracking() on post.PuestoId equals puesto.Id into puestoJoin
               from puesto in puestoJoin.DefaultIfEmpty()
               join emp in db.Empresas.AsNoTracking() on puesto.EmpresaId equals emp.Id into empJoin
               from emp in empJoin.DefaultIfEmpty()
               join cand in db.Candidatos.AsNoTracking() on post.CandidatoId equals cand.Id
               join u in db.Users.AsNoTracking() on cand.UsuarioId equals u.Id
               where post.Id == id
               select new PostulacionDto(
                   post.Id,
                   post.PuestoId,
                   puesto != null ? puesto.Titulo : "Puesto general",
                   puesto != null ? puesto.EmpresaId : Guid.Empty,
                   emp != null ? emp.RazonSocial : "",
                   post.CandidatoId,
                   cand.Nombre ?? "Anonimizado",
                   cand.Apellido ?? "",
                   u.Email ?? "",
                   post.ReclutadorId,
                   post.Estado,
                   post.FechaAlta))
            .FirstOrDefaultAsync(ct);

    public Task<bool> ExistePostulacionAsync(Guid puestoId, Guid candidatoId, CancellationToken ct = default) =>
        db.Postulaciones.AsNoTracking().AnyAsync(p => p.PuestoId == puestoId && p.CandidatoId == candidatoId, ct);

    public Task AgregarPostulacionAsync(Postulacion postulacion, CancellationToken ct = default)
    {
        db.Postulaciones.Add(postulacion);
        return Task.CompletedTask;
    }

    // ---------- Candidatos ----------

    public async Task<PaginadoDto<CandidatoDto>> ListarCandidatosAsync(
        Guid? empresaIdReclutador,
        Guid? reclutadorIdActual,
        int page,
        int pageSize,
        string? busqueda = null,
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
            var puestosDeEmpresa = db.Puestos.AsNoTracking()
                .Where(p => p.EmpresaId == empId)
                .Select(p => p.Id);

            query = query.Where(x => db.Postulaciones.AsNoTracking().Any(p =>
                p.CandidatoId == x.c.Id &&
                (puestosDeEmpresa.Contains(p.PuestoId) ||
                 reclutadoresDeEmpresa.Contains(p.ReclutadorId) ||
                 usuariosReclutadoresEmpresa.Contains(p.ReclutadorId))));
        }
        else if (reclutadorIdActual is { } recId && recId != Guid.Empty)
        {
            query = query.Where(x => db.Postulaciones.AsNoTracking().Any(p =>
                p.CandidatoId == x.c.Id && p.ReclutadorId == recId));
        }

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var termino = busqueda.Trim().ToLower();
            query = query.Where(x =>
                (x.c.Nombre ?? "").ToLower().Contains(termino) ||
                (x.c.Apellido ?? "").ToLower().Contains(termino) ||
                (x.u.Email ?? "").ToLower().Contains(termino) ||
                (x.c.NumeroDocumento ?? "").ToLower().Contains(termino));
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

    public Task<Candidato?> ObtenerCandidatoPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default) =>
        db.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId, ct);

    public async Task<Candidato?> ObtenerCandidatoPorEmailAsync(string email, CancellationToken ct = default)
    {
        var emailNorm = email.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(emailNorm)) return null;
        return await (from c in db.Candidatos
                      join u in db.Users.AsNoTracking() on c.UsuarioId equals u.Id
                      where !c.Anonimizado && u.NormalizedEmail == emailNorm
                      select c)
            .FirstOrDefaultAsync(ct);
    }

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

            var puestosEmpresa = await db.Puestos.AsNoTracking()
                .Where(p => p.EmpresaId == empresaId)
                .Select(p => p.Id)
                .ToListAsync(ct);
            var setPuestos = puestosEmpresa.ToHashSet();

            return await db.Postulaciones.AsNoTracking()
                .AnyAsync(p => p.CandidatoId == candidatoId && (setPuestos.Contains(p.PuestoId) || idsValidos.Contains(p.ReclutadorId)), ct);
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

    public Task DescartarCandidatoEnMemoriaAsync(Candidato candidato, CancellationToken ct = default)
    {
        db.Candidatos.Remove(candidato);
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

    // ---------- Consentimiento Informado (GES-05) ----------

    public Task<ConsentimientoInformado?> ObtenerConsentimientoVigenteAsync(
        Guid candidatoId,
        string versionTexto,
        CancellationToken ct = default) =>
        db.Consentimientos.AsNoTracking()
            .Where(c => c.CandidatoId == candidatoId && c.VersionTexto == versionTexto && c.AceptaTratamientoDatos && c.AceptaUsoIA)
            .OrderByDescending(c => c.FechaHora)
            .FirstOrDefaultAsync(ct);

    public Task AgregarConsentimientoAsync(ConsentimientoInformado consentimiento, CancellationToken ct = default)
    {
        db.Consentimientos.Add(consentimiento);
        return Task.CompletedTask;
    }

    // ---------- Tablero del Reclutador (GES-07) ----------

    public async Task<PaginadoDto<FilaTableroConsulta>> ConsultarTableroAsync(
        ISpecification<FilaTableroConsulta>? especificacion,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = from post in db.Postulaciones.AsNoTracking()
                    join puesto in db.Puestos.AsNoTracking() on post.PuestoId equals puesto.Id into puestoJoin
                    from puesto in puestoJoin.DefaultIfEmpty()
                    join emp in db.Empresas.AsNoTracking() on puesto.EmpresaId equals emp.Id into empJoin
                    from emp in empJoin.DefaultIfEmpty()
                    join cand in db.Candidatos.AsNoTracking() on post.CandidatoId equals cand.Id
                    join u in db.Users.AsNoTracking() on cand.UsuarioId equals u.Id
                    select new FilaTableroConsulta
                    {
                        PostulacionId = post.Id,
                        PuestoId = post.PuestoId,
                        PuestoTitulo = puesto != null ? puesto.Titulo : "Puesto general",
                        EmpresaId = puesto != null
                            ? puesto.EmpresaId
                            : db.Reclutadores.AsNoTracking()
                                .Where(r => r.Id == post.ReclutadorId || r.UsuarioId == post.ReclutadorId)
                                .Select(r => r.EmpresaId)
                                .FirstOrDefault(),
                        EmpresaRazonSocial = emp != null
                            ? emp.RazonSocial
                            : (from r in db.Reclutadores.AsNoTracking()
                               join er in db.Empresas.AsNoTracking() on r.EmpresaId equals er.Id
                               where r.Id == post.ReclutadorId || r.UsuarioId == post.ReclutadorId
                               select er.RazonSocial).FirstOrDefault() ?? "",
                        CandidatoId = post.CandidatoId,
                        CandidatoUsuarioId = cand.UsuarioId,
                        CandidatoNombre = cand.Nombre ?? "Anonimizado",
                        CandidatoApellido = cand.Apellido ?? "",
                        CandidatoEmail = u.Email ?? "",
                        CandidatoDocumento = cand.NumeroDocumento ?? "",
                        ReclutadorId = post.ReclutadorId,
                        TieneEvaluacionAutodesbloqueada = db.Evaluaciones.Any(ev => ev.PostulacionId == post.Id && ev.Autodesbloqueada),
                        EstadoPostulacion = post.Estado,
                        FechaAlta = post.FechaAlta,
                    };

        if (especificacion is not null)
        {
            query = query.Where(especificacion.Criterio);
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(f => f.FechaAlta)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PaginadoDto<FilaTableroConsulta>(items, total, page, pageSize);
    }

    // ---------- Solicitudes de Derechos y Exportación (GES-08) ----------

    public async Task<PaginadoDto<SolicitudDerechosDto>> ListarSolicitudesDerechosAsync(
        Guid? candidatoIdFiltro,
        string? estadoFiltro,
        string? tipoFiltro,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.SolicitudesDerechos.AsNoTracking().AsQueryable();

        if (candidatoIdFiltro is { } candId && candId != Guid.Empty)
            query = query.Where(s => s.CandidatoId == candId);

        if (!string.IsNullOrWhiteSpace(estadoFiltro))
        {
            var est = estadoFiltro.Trim();
            query = query.Where(s => s.Estado == est);
        }

        if (!string.IsNullOrWhiteSpace(tipoFiltro))
        {
            var t = tipoFiltro.Trim();
            query = query.Where(s => s.Tipo == t);
        }

        var total = await query.CountAsync(ct);
        var entidades = await query
            .OrderByDescending(s => s.FechaSolicitud)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = entidades
            .Select(s => new SolicitudDerechosDto(
                s.Id,
                s.CandidatoId,
                s.Tipo,
                s.Estado,
                s.FechaSolicitud,
                s.CalcularFechaVencimientoLegal(),
                s.FechaResolucion,
                s.Observaciones))
            .ToList();

        return new PaginadoDto<SolicitudDerechosDto>(items, total, page, pageSize);
    }

    public Task<SolicitudDerechos?> ObtenerSolicitudDerechosAsync(Guid id, CancellationToken ct = default) =>
        db.SolicitudesDerechos.FirstOrDefaultAsync(s => s.Id == id, ct);

    public Task AgregarSolicitudDerechosAsync(SolicitudDerechos solicitud, CancellationToken ct = default)
    {
        db.SolicitudesDerechos.Add(solicitud);
        return Task.CompletedTask;
    }

    public async Task AnonimizarUsuarioDeCandidatoAsync(Guid usuarioId, Guid candidatoId, CancellationToken ct = default)
    {
        var usuario = await db.Users.FirstOrDefaultAsync(u => u.Id == usuarioId, ct);
        if (usuario is null) return;

        var emailAnonimo = $"anonimizado-{candidatoId:N}@suprimido.local";
        usuario.Email = emailAnonimo;
        usuario.NormalizedEmail = emailAnonimo.ToUpperInvariant();
        usuario.UserName = emailAnonimo;
        usuario.NormalizedUserName = emailAnonimo.ToUpperInvariant();
        usuario.PasswordHash = null;
        usuario.SecurityStamp = Guid.NewGuid().ToString("N");
        usuario.LockoutEnabled = true;
        usuario.LockoutEnd = DateTimeOffset.MaxValue;
    }

    public async Task<IReadOnlyList<ConsentimientoExportadoDto>> ListarConsentimientosDeCandidatoAsync(
        Guid candidatoId,
        CancellationToken ct = default) =>
        await db.Consentimientos.AsNoTracking()
            .Where(c => c.CandidatoId == candidatoId)
            .OrderByDescending(c => c.FechaHora)
            .Select(c => new ConsentimientoExportadoDto(
                c.Id,
                c.VersionTexto,
                c.AceptaTratamientoDatos,
                c.AceptaUsoIA,
                c.FechaHora))
            .ToListAsync(ct);

    // ---------- Reuniones (GES-09) ----------

    public async Task<IReadOnlyList<ReunionDto>> ListarReunionesAsync(
        Guid? empresaIdFiltro,
        Guid? reclutadorIdFiltro,
        Guid? candidatoIdFiltro,
        Guid? postulacionIdFiltro,
        CancellationToken ct = default)
    {
        var query = from r in db.Reuniones.AsNoTracking()
                    join post in db.Postulaciones.AsNoTracking() on r.PostulacionId equals post.Id
                    join puesto in db.Puestos.AsNoTracking() on post.PuestoId equals puesto.Id into puestoJoin
                    from puesto in puestoJoin.DefaultIfEmpty()
                    join cand in db.Candidatos.AsNoTracking() on post.CandidatoId equals cand.Id
                    select new { r, post, puesto, cand };

        if (postulacionIdFiltro is { } pid && pid != Guid.Empty)
            query = query.Where(x => x.r.PostulacionId == pid);

        if (candidatoIdFiltro is { } candId && candId != Guid.Empty)
            query = query.Where(x => x.post.CandidatoId == candId);

        if (empresaIdFiltro is { } empId && empId != Guid.Empty)
        {
            var reclutadoresEmpresa = db.Reclutadores.AsNoTracking()
                .Where(rec => rec.EmpresaId == empId)
                .Select(rec => rec.Id);
            var usuariosReclutadoresEmpresa = db.Reclutadores.AsNoTracking()
                .Where(rec => rec.EmpresaId == empId)
                .Select(rec => rec.UsuarioId);

            query = query.Where(x =>
                (x.puesto != null && x.puesto.EmpresaId == empId) ||
                reclutadoresEmpresa.Contains(x.post.ReclutadorId) ||
                usuariosReclutadoresEmpresa.Contains(x.post.ReclutadorId));
        }
        else if (reclutadorIdFiltro is { } recId && recId != Guid.Empty)
        {
            query = query.Where(x =>
                x.post.ReclutadorId == recId ||
                (x.puesto == null &&
                    (x.post.ReclutadorId == x.cand.UsuarioId ||
                     db.Evaluaciones.Any(ev => ev.PostulacionId == x.post.Id && ev.Autodesbloqueada))));
        }

        var filas = await query
            .OrderBy(x => x.r.FechaHora)
            .Select(x => new
            {
                x.r.Id,
                x.r.PostulacionId,
                PuestoTitulo = x.puesto != null ? x.puesto.Titulo : "Puesto general",
                CandidatoNombre = ((x.cand.Nombre ?? "Anonimizado") + " " + (x.cand.Apellido ?? "")).Trim(),
                x.r.FechaHora,
                x.r.Modalidad,
                x.r.Estado,
            })
            .ToListAsync(ct);

        if (filas.Count == 0) return [];

        var idsReuniones = filas.Select(f => f.Id).ToList();
        var participantes = await db.ReunionesParticipantes.AsNoTracking()
            .Where(rp => idsReuniones.Contains(rp.ReunionId))
            .ToListAsync(ct);

        var mapaPart = participantes
            .GroupBy(rp => rp.ReunionId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<Guid>)g.Select(x => x.UsuarioId).ToList());

        return filas
            .Select(f => new ReunionDto(
                f.Id,
                f.PostulacionId,
                f.PuestoTitulo,
                f.CandidatoNombre,
                f.FechaHora,
                f.Modalidad,
                f.Estado,
                mapaPart.GetValueOrDefault(f.Id, [])))
            .ToList();
    }

    public Task<Reunion?> ObtenerReunionConParticipantesAsync(Guid id, CancellationToken ct = default) =>
        db.Reuniones
            .Include(r => r.Participantes)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<ReunionDto?> ObtenerReunionDtoAsync(Guid id, CancellationToken ct = default)
    {
        var lista = await ListarReunionesAsync(null, null, null, null, ct);
        return lista.FirstOrDefault(r => r.Id == id);
    }

    public Task AgregarReunionAsync(Reunion reunion, CancellationToken ct = default)
    {
        db.Reuniones.Add(reunion);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);
}
