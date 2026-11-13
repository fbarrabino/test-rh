using System.Linq.Expressions;
using TestRH.Domain.Gestion;

namespace TestRH.Domain.Especificaciones;

/// <summary>
/// Proyección consultable de una postulación en el tablero del reclutador (RF-11, GES-07).
/// Sobre ella se componen y traducen a EF Core las especificaciones concretas.
/// </summary>
public sealed class FilaTableroConsulta
{
    public Guid PostulacionId { get; init; }
    public Guid PuestoId { get; init; }
    public string PuestoTitulo { get; init; } = "";
    public Guid EmpresaId { get; init; }
    public string EmpresaRazonSocial { get; init; } = "";
    public Guid CandidatoId { get; init; }
    public Guid CandidatoUsuarioId { get; init; }
    public string CandidatoNombre { get; init; } = "";
    public string CandidatoApellido { get; init; } = "";
    public string CandidatoEmail { get; init; } = "";
    public string CandidatoDocumento { get; init; } = "";
    public Guid ReclutadorId { get; init; }
    public bool TieneEvaluacionAutodesbloqueada { get; init; }
    public string EstadoPostulacion { get; init; } = "";
    public DateTime FechaAlta { get; init; }
}

/// <summary>
/// Filtra las filas de un reclutador sin empresa asignada (sus propias postulaciones y autodesbloqueos generales).
/// </summary>
public sealed class PorReclutadorSinEmpresaSpecification(Guid? usuarioId, Guid? reclutadorId) : Specification<FilaTableroConsulta>
{
    private readonly Guid? usuarioId = usuarioId is { } u && u != Guid.Empty ? u : null;
    private readonly Guid? reclutadorId = reclutadorId is { } r && r != Guid.Empty ? r : null;

    public override Expression<Func<FilaTableroConsulta, bool>> Criterio =>
        fila =>
            (usuarioId != null && fila.ReclutadorId == usuarioId.Value) ||
            (reclutadorId != null && fila.ReclutadorId == reclutadorId.Value) ||
            (fila.EmpresaId == Guid.Empty &&
                (fila.ReclutadorId == fila.CandidatoUsuarioId || fila.TieneEvaluacionAutodesbloqueada));
}

/// <summary>
/// Filtra las filas cuyos puestos pertenecen a la empresa indicada (obligatoria para RNF-01).
/// </summary>
public sealed class DeLaEmpresaSpecification : Specification<FilaTableroConsulta>
{
    private readonly Guid empresaId;

    public DeLaEmpresaSpecification(Guid empresaId)
    {
        if (empresaId == Guid.Empty)
            throw new ArgumentException("El identificador de empresa es obligatorio para el aislamiento del tablero.", nameof(empresaId));
        this.empresaId = empresaId;
    }

    public override Expression<Func<FilaTableroConsulta, bool>> Criterio =>
        fila => fila.EmpresaId == empresaId;
}

/// <summary>
/// Filtra las filas del tablero por puesto de trabajo (<see cref="FilaTableroConsulta.PuestoId"/>).
/// </summary>
public sealed class PorPuestoSpecification : Specification<FilaTableroConsulta>
{
    private readonly Guid puestoId;

    public PorPuestoSpecification(Guid puestoId)
    {
        if (puestoId == Guid.Empty)
            throw new ArgumentException("El identificador del puesto es obligatorio.", nameof(puestoId));
        this.puestoId = puestoId;
    }

    public override Expression<Func<FilaTableroConsulta, bool>> Criterio =>
        fila => fila.PuestoId == puestoId;
}

/// <summary>
/// Filtra las filas por coincidencia parcial (insensible a mayúsculas) en nombre, apellido, documento o correo del candidato.
/// </summary>
public sealed class PorCandidatoSpecification : Specification<FilaTableroConsulta>
{
    private readonly string terminoMinusculas;

    public PorCandidatoSpecification(string textoBusqueda)
    {
        if (string.IsNullOrWhiteSpace(textoBusqueda))
            throw new ArgumentException("El término de búsqueda de candidato no puede estar vacío.", nameof(textoBusqueda));
        terminoMinusculas = textoBusqueda.Trim().ToLowerInvariant();
    }

    public override Expression<Func<FilaTableroConsulta, bool>> Criterio =>
        fila =>
            fila.CandidatoNombre.ToLower().Contains(terminoMinusculas) ||
            fila.CandidatoApellido.ToLower().Contains(terminoMinusculas) ||
            fila.CandidatoDocumento.ToLower().Contains(terminoMinusculas) ||
            fila.CandidatoEmail.ToLower().Contains(terminoMinusculas);
}

/// <summary>
/// Filtra las filas por etapa del proceso (<see cref="Postulacion.Estado"/> o etapa equivalente de evaluación).
/// </summary>
public sealed class PorEtapaSpecification : Specification<FilaTableroConsulta>
{
    private readonly string etapaNormalizada;

    public PorEtapaSpecification(string etapa)
    {
        if (string.IsNullOrWhiteSpace(etapa))
            throw new ArgumentException("La etapa es obligatoria.", nameof(etapa));

        var limpia = etapa.Trim();
        etapaNormalizada = limpia switch
        {
            "Asignada" or "EnCurso" => Postulacion.EnEvaluacion,
            "Corregida" => Postulacion.Evaluada,
            _ => limpia,
        };
    }

    public override Expression<Func<FilaTableroConsulta, bool>> Criterio =>
        fila => fila.EstadoPostulacion == etapaNormalizada;
}
