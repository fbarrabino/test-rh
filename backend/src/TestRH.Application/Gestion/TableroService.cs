using TestRH.Application.Auth;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Especificaciones;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Gestion;

public sealed record FilaTableroDto(
    Guid PostulacionId,
    Guid PuestoId,
    string PuestoTitulo,
    Guid EmpresaId,
    string EmpresaRazonSocial,
    Guid CandidatoId,
    string CandidatoNombre,
    string CandidatoApellido,
    string CandidatoEmail,
    string CandidatoDocumento,
    string Etapa,
    DateTime FechaPostulacion,
    int EvaluacionesTotal,
    int EvaluacionesAsignadas,
    int EvaluacionesEnCurso,
    int EvaluacionesCorregidas,
    Guid? UltimaEvaluacionId);

public sealed record FiltroTableroRequest(
    int Page = 1,
    int PageSize = 10,
    Guid? PuestoId = null,
    string? Candidato = null,
    string? Etapa = null,
    Guid? EmpresaId = null);

/// <summary>
/// Servicio del tablero del reclutador (GES-07, RF-11, RNF-01, RNF-04, contrato C-10).
/// Compone especificaciones de dominio y enriquece cada fila con el estado de sus evaluaciones.
/// </summary>
public sealed class TableroService(
    IGestionRepositorio repo,
    ICurrentUser currentUser,
    IEstadoEvaluacionLectura estadoEvaluaciones)
{
    public async Task<PaginadoDto<FilaTableroDto>> ConsultarAsync(
        FiltroTableroRequest filtro,
        CancellationToken ct = default)
    {
        var page = filtro.Page < 1 ? 1 : filtro.Page;
        var pageSize = filtro.PageSize is < 1 or > 100 ? 10 : filtro.PageSize;

        ISpecification<FilaTableroConsulta>? especificacion = null;

        if (currentUser.Rol != Roles.Administrador)
        {
            if (currentUser.EmpresaId is { } empUsuario && empUsuario != Guid.Empty)
            {
                especificacion = new DeLaEmpresaSpecification(empUsuario);
            }
            else if (currentUser.ReclutadorId is not null || currentUser.UsuarioId is not null)
            {
                especificacion = new PorReclutadorSinEmpresaSpecification(currentUser.UsuarioId, currentUser.ReclutadorId);
            }
            else
            {
                return new PaginadoDto<FilaTableroDto>([], 0, page, pageSize);
            }
        }
        else if (filtro.EmpresaId is { } empFiltro && empFiltro != Guid.Empty)
        {
            especificacion = new DeLaEmpresaSpecification(empFiltro);
        }

        if (filtro.PuestoId is { } pid && pid != Guid.Empty)
        {
            var porPuesto = new PorPuestoSpecification(pid);
            especificacion = especificacion is null ? porPuesto : especificacion.And(porPuesto);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Candidato))
        {
            var porCandidato = new PorCandidatoSpecification(filtro.Candidato);
            especificacion = especificacion is null ? porCandidato : especificacion.And(porCandidato);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Etapa))
        {
            var porEtapa = new PorEtapaSpecification(filtro.Etapa);
            especificacion = especificacion is null ? porEtapa : especificacion.And(porEtapa);
        }

        var paginaBase = await repo.ConsultarTableroAsync(especificacion, page, pageSize, ct);
        if (paginaBase.Items.Count == 0)
            return new PaginadoDto<FilaTableroDto>([], paginaBase.Total, page, pageSize);

        var enriquecidas = new List<FilaTableroDto>(paginaBase.Items.Count);
        foreach (var fila in paginaBase.Items)
        {
            var evals = await estadoEvaluaciones.ObtenerPorPostulacionAsync(fila.PostulacionId, ct);
            var asignadas = evals.Count(e => e.Estado == EstadosEvaluacion.Asignada);
            var enCurso = evals.Count(e => e.Estado == EstadosEvaluacion.EnCurso);
            var corregidas = evals.Count(e => e.Estado == EstadosEvaluacion.Corregida);
            var ultimaEvalId = evals.FirstOrDefault()?.EvaluacionId;

            enriquecidas.Add(new FilaTableroDto(
                fila.PostulacionId,
                fila.PuestoId,
                fila.PuestoTitulo,
                fila.EmpresaId,
                fila.EmpresaRazonSocial,
                fila.CandidatoId,
                fila.CandidatoNombre,
                fila.CandidatoApellido,
                fila.CandidatoEmail,
                fila.CandidatoDocumento,
                fila.EstadoPostulacion,
                fila.FechaAlta,
                evals.Count,
                asignadas,
                enCurso,
                corregidas,
                ultimaEvalId));
        }

        return new PaginadoDto<FilaTableroDto>(enriquecidas, paginaBase.Total, page, pageSize);
    }
}
