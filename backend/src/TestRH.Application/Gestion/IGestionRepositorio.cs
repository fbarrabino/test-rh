using TestRH.Application.IA;
using TestRH.Domain.Especificaciones;
using TestRH.Domain.Gestion;

namespace TestRH.Application.Gestion;

public interface IGestionRepositorio
{
    // Empresas
    Task<PaginadoDto<EmpresaDto>> ListarEmpresasAsync(int page, int pageSize, bool incluirInactivas, string? busqueda = null, CancellationToken ct = default);
    Task<Empresa?> ObtenerEmpresaAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExisteCuitEmpresaAsync(string cuitNormalizado, Guid? excluirId = null, CancellationToken ct = default);
    Task AgregarEmpresaAsync(Empresa empresa, CancellationToken ct = default);

    // Reclutadores
    Task<PaginadoDto<ReclutadorDto>> ListarReclutadoresAsync(Guid? empresaIdFiltro, int page, int pageSize, bool incluirInactivos, string? busqueda = null, CancellationToken ct = default);
    Task<Reclutador?> ObtenerReclutadorAsync(Guid id, CancellationToken ct = default);
    Task<Reclutador?> ObtenerReclutadorPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
    Task<ReclutadorDto?> ObtenerReclutadorDtoAsync(Guid id, CancellationToken ct = default);
    Task AgregarReclutadorAsync(Reclutador reclutador, CancellationToken ct = default);
    Task<PaginadoDto<ReclutadorIndependienteDto>> ListarReclutadoresIndependientesAsync(int page, int pageSize, string? busqueda = null, CancellationToken ct = default);
    Task<UsuarioReclutadorParaVincular?> ObtenerUsuarioReclutadorParaVincularAsync(Guid usuarioId, CancellationToken ct = default);
    Task<int> ContarDuenosActivosEmpresaAsync(Guid empresaId, Guid? excluirReclutadorId = null, CancellationToken ct = default) =>
        Task.FromResult(1);

    // Invitaciones a reclutadores
    Task<IReadOnlyList<InvitacionReclutadorDto>> ListarInvitacionesAsync(Guid? empresaIdFiltro, DateTime ahoraUtc, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<InvitacionReclutadorDto>>([]);
    Task<IReadOnlyList<InvitacionReclutadorDto>> ListarInvitacionesPendientesPorEmailAsync(string email, DateTime ahoraUtc, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<InvitacionReclutadorDto>>([]);
    Task<InvitacionReclutador?> ObtenerInvitacionAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult<InvitacionReclutador?>(null);
    Task<InvitacionReclutador?> ObtenerInvitacionPorCodigoAsync(string codigoNormalizado, CancellationToken ct = default) =>
        Task.FromResult<InvitacionReclutador?>(null);
    Task<bool> ExisteInvitacionPendienteAsync(Guid empresaId, string emailNormalizado, DateTime ahoraUtc, CancellationToken ct = default) =>
        Task.FromResult(false);
    Task<bool> ExisteReclutadorConEmailAsync(string emailNormalizado, CancellationToken ct = default) =>
        Task.FromResult(false);
    Task AgregarInvitacionAsync(InvitacionReclutador invitacion, CancellationToken ct = default) =>
        Task.CompletedTask;

    // Puestos y Perfil Requerido (GES-03)
    Task<PaginadoDto<PuestoDto>> ListarPuestosAsync(Guid? empresaIdFiltro, int page, int pageSize, bool incluirInactivos, string? busqueda = null, CancellationToken ct = default);
    Task<Puesto?> ObtenerPuestoConPerfilAsync(Guid id, CancellationToken ct = default);
    Task<PuestoDto?> ObtenerPuestoDtoAsync(Guid id, CancellationToken ct = default);
    Task<bool> PuestoTienePostulacionesAsync(Guid puestoId, CancellationToken ct = default);
    Task AgregarPuestoAsync(Puesto puesto, CancellationToken ct = default);
    Task EliminarPuestoAsync(Puesto puesto, CancellationToken ct = default);
    Task ReemplazarPerfilPuestoAsync(Puesto puesto, IReadOnlyList<(string InstrumentoCodigo, string DimensionCodigo, decimal ValorMin, decimal ValorMax)> nuevasDimensiones, CancellationToken ct = default);
    Task<IReadOnlyList<PuestoDimensionDto>> ObtenerPerfilPuestoAsync(Guid puestoId, CancellationToken ct = default);
    Task<PostulacionLecturaDto?> ObtenerPostulacionLecturaAsync(Guid postulacionId, CancellationToken ct = default);
    Task<PuestoLecturaDto?> ObtenerPuestoLecturaAsync(Guid puestoId, CancellationToken ct = default);

    // Postulaciones (GES-04)
    Task<PaginadoDto<PostulacionDto>> ListarPostulacionesAsync(
        Guid? empresaIdFiltro,
        Guid? reclutadorIdFiltro,
        Guid? candidatoIdFiltro,
        Guid? puestoIdFiltro,
        string? estadoFiltro,
        int page,
        int pageSize,
        CancellationToken ct = default);
    Task<Postulacion?> ObtenerPostulacionEntidadAsync(Guid id, CancellationToken ct = default);
    Task<PostulacionDto?> ObtenerPostulacionDtoAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistePostulacionAsync(Guid puestoId, Guid candidatoId, CancellationToken ct = default);
    Task AgregarPostulacionAsync(Postulacion postulacion, CancellationToken ct = default);

    // Candidatos
    Task<PaginadoDto<CandidatoDto>> ListarCandidatosAsync(Guid? empresaIdReclutador, Guid? reclutadorIdActual, int page, int pageSize, string? busqueda = null, CancellationToken ct = default);
    Task<Candidato?> ObtenerCandidatoAsync(Guid id, CancellationToken ct = default);
    Task<Candidato?> ObtenerCandidatoPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default);
    Task<Candidato?> ObtenerCandidatoPorEmailAsync(string email, CancellationToken ct = default) => Task.FromResult<Candidato?>(null);
    Task<Candidato?> ObtenerCandidatoPorDocumentoAsync(string tipoDocumento, string numeroDocumento, CancellationToken ct = default);
    Task<bool> ExisteDocumentoCandidatoAsync(string tipoDocumento, string numeroDocumento, Guid? excluirId = null, CancellationToken ct = default);
    Task<CandidatoDto?> ObtenerCandidatoDtoAsync(Guid id, CancellationToken ct = default);
    Task<bool> CandidatoTienePostulacionEnEmpresaAsync(Guid candidatoId, Guid empresaId, Guid? reclutadorIdActual, CancellationToken ct = default);
    Task AgregarCandidatoAsync(Candidato candidato, CancellationToken ct = default);
    Task DescartarCandidatoEnMemoriaAsync(Candidato candidato, CancellationToken ct = default);
    Task AsegurarVinculoCandidatoEmpresaAsync(Guid candidatoId, Guid reclutadorId, Guid? puestoId, DateTime fechaUtc, CancellationToken ct = default);

    // Consentimiento Informado (GES-05)
    Task<ConsentimientoInformado?> ObtenerConsentimientoVigenteAsync(Guid candidatoId, string versionTexto, CancellationToken ct = default);
    Task AgregarConsentimientoAsync(ConsentimientoInformado consentimiento, CancellationToken ct = default);

    // Tablero del Reclutador (GES-07)
    Task<PaginadoDto<FilaTableroConsulta>> ConsultarTableroAsync(
        ISpecification<FilaTableroConsulta>? especificacion,
        int page,
        int pageSize,
        CancellationToken ct = default);

    // Solicitudes de Derechos y Exportación (GES-08)
    Task<PaginadoDto<SolicitudDerechosDto>> ListarSolicitudesDerechosAsync(
        Guid? candidatoIdFiltro,
        string? estadoFiltro,
        string? tipoFiltro,
        int page,
        int pageSize,
        CancellationToken ct = default);
    Task<SolicitudDerechos?> ObtenerSolicitudDerechosAsync(Guid id, CancellationToken ct = default);
    Task AgregarSolicitudDerechosAsync(SolicitudDerechos solicitud, CancellationToken ct = default);
    Task AnonimizarUsuarioDeCandidatoAsync(Guid usuarioId, Guid candidatoId, CancellationToken ct = default);
    Task<IReadOnlyList<ConsentimientoExportadoDto>> ListarConsentimientosDeCandidatoAsync(Guid candidatoId, CancellationToken ct = default);

    // Reuniones (GES-09)
    Task<IReadOnlyList<ReunionDto>> ListarReunionesAsync(
        Guid? empresaIdFiltro,
        Guid? reclutadorIdFiltro,
        Guid? candidatoIdFiltro,
        Guid? postulacionIdFiltro,
        CancellationToken ct = default);
    Task<Reunion?> ObtenerReunionConParticipantesAsync(Guid id, CancellationToken ct = default);
    Task<ReunionDto?> ObtenerReunionDtoAsync(Guid id, CancellationToken ct = default);
    Task AgregarReunionAsync(Reunion reunion, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
