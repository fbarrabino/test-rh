using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.Gestion;
using TestRH.Application.IA;
using TestRH.Application.Persistencia;
using TestRH.Domain;
using TestRH.Domain.Gestion;

namespace TestRH.Application.Tests;

public sealed class ConsentimientoTests
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void ConsentimientoInformado_registrar_sin_ambas_aceptaciones_lanza_excepcion(bool aceptaDatos, bool aceptaIA)
    {
        Assert.Throws<InvalidOperationException>(() =>
            ConsentimientoInformado.Registrar(Guid.NewGuid(), aceptaDatos, aceptaIA, DateTime.UtcNow, "1.0"));
    }

    [Fact]
    public async Task ConsentimientoService_cambio_de_version_invalida_consentimiento_anterior_hasta_nueva_aceptacion()
    {
        var candidato = Candidato.Registrar(Guid.NewGuid(), "Lucia", "Paz");
        var repo = new FakeGestionConsentimientoRepo(candidato);
        var currentUser = new FakeCurrentUserCandidato(candidato.UsuarioId, candidato.Id);
        var auditoria = new FakeAuditoriaRegistro();
        var uow = new FakeUow();
        var opciones = new ConsentimientoOptions { VersionTexto = "1.0" };

        var servicioV1 = new ConsentimientoService(
            repo, currentUser, auditoria, uow, opciones, TimeProvider.System);

        Assert.False(await servicioV1.TieneConsentimientoVigenteAsync(candidato.Id));

        // Rechaza aceptacion parcial
        var falloParcial = await servicioV1.RegistrarAceptacionAsync(new RegistrarConsentimientoRequest(true, false));
        Assert.False(falloParcial.Exito);
        Assert.False(await servicioV1.TieneConsentimientoVigenteAsync(candidato.Id));

        // Acepta version 1.0
        var okV1 = await servicioV1.RegistrarAceptacionAsync(new RegistrarConsentimientoRequest(true, true));
        Assert.True(okV1.Exito);
        Assert.True(await servicioV1.TieneConsentimientoVigenteAsync(candidato.Id));
        Assert.Equal(1, auditoria.Registros);

        // Si sube la version vigente a 2.0, TieneConsentimientoVigenteAsync devuelve false hasta aceptar 2.0
        var opcionesV2 = new ConsentimientoOptions { VersionTexto = "2.0" };
        var servicioV2 = new ConsentimientoService(
            repo, currentUser, auditoria, uow, opcionesV2, TimeProvider.System);

        Assert.False(await servicioV2.TieneConsentimientoVigenteAsync(candidato.Id));

        var okV2 = await servicioV2.RegistrarAceptacionAsync(new RegistrarConsentimientoRequest(true, true));
        Assert.True(okV2.Exito);
        Assert.True(await servicioV2.TieneConsentimientoVigenteAsync(candidato.Id));
        Assert.Equal(2, auditoria.Registros);
    }

    private sealed class FakeCurrentUserCandidato(Guid usuarioId, Guid candidatoId) : ICurrentUser
    {
        public Guid? UsuarioId => usuarioId;
        public string? Rol => Roles.Candidato;
        public Guid? EmpresaId => null;
        public Guid? ReclutadorId => null;
        public Guid? CandidatoId => candidatoId;
        public bool EstaAutenticado => true;
    }

    private sealed class FakeAuditoriaRegistro : IAuditoriaRegistro
    {
        public int Registros { get; private set; }
        public Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default)
        {
            Registros++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUow : IUnidadDeTrabajo
    {
        public Task EjecutarAsync(Func<CancellationToken, Task> operacion, CancellationToken ct = default) => operacion(ct);
    }

    private sealed class FakeGestionConsentimientoRepo(Candidato candidato) : IGestionRepositorio
    {
        private readonly List<ConsentimientoInformado> consentimientos = [];

        public Task<Candidato?> ObtenerCandidatoAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(id == candidato.Id ? candidato : null);

        public Task<Candidato?> ObtenerCandidatoPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default) =>
            Task.FromResult(usuarioId == candidato.UsuarioId ? candidato : null);

        public Task<ConsentimientoInformado?> ObtenerConsentimientoVigenteAsync(Guid candidatoId, string versionTexto, CancellationToken ct = default) =>
            Task.FromResult(consentimientos.LastOrDefault(c =>
                c.CandidatoId == candidatoId &&
                c.VersionTexto == versionTexto &&
                c.AceptaTratamientoDatos &&
                c.AceptaUsoIA));

        public Task AgregarConsentimientoAsync(ConsentimientoInformado consentimiento, CancellationToken ct = default)
        {
            consentimientos.Add(consentimiento);
            return Task.CompletedTask;
        }

        public Task<PaginadoDto<EmpresaDto>> ListarEmpresasAsync(int page, int pageSize, bool incluirInactivas, string? busqueda = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Empresa?> ObtenerEmpresaAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<bool> ExisteCuitEmpresaAsync(string cuitNormalizado, Guid? excluirId = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AgregarEmpresaAsync(Empresa empresa, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PaginadoDto<ReclutadorDto>> ListarReclutadoresAsync(Guid? empresaIdFiltro, int page, int pageSize, bool incluirInactivos, string? busqueda = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Reclutador?> ObtenerReclutadorAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Reclutador?> ObtenerReclutadorPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<ReclutadorDto?> ObtenerReclutadorDtoAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AgregarReclutadorAsync(Reclutador reclutador, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PaginadoDto<ReclutadorIndependienteDto>> ListarReclutadoresIndependientesAsync(int page, int pageSize, string? busqueda = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<UsuarioReclutadorParaVincular?> ObtenerUsuarioReclutadorParaVincularAsync(Guid usuarioId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PaginadoDto<PuestoDto>> ListarPuestosAsync(Guid? empresaIdFiltro, int page, int pageSize, bool incluirInactivos, string? busqueda = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Puesto?> ObtenerPuestoConPerfilAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PuestoDto?> ObtenerPuestoDtoAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<bool> PuestoTienePostulacionesAsync(Guid puestoId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AgregarPuestoAsync(Puesto puesto, CancellationToken ct = default) => throw new NotImplementedException();
        public Task EliminarPuestoAsync(Puesto puesto, CancellationToken ct = default) => throw new NotImplementedException();
        public Task ReemplazarPerfilPuestoAsync(Puesto puesto, IReadOnlyList<(string InstrumentoCodigo, string DimensionCodigo, decimal ValorMin, decimal ValorMax)> nuevasDimensiones, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<PuestoDimensionDto>> ObtenerPerfilPuestoAsync(Guid puestoId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PostulacionLecturaDto?> ObtenerPostulacionLecturaAsync(Guid postulacionId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PuestoLecturaDto?> ObtenerPuestoLecturaAsync(Guid puestoId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PaginadoDto<PostulacionDto>> ListarPostulacionesAsync(Guid? empresaIdFiltro, Guid? reclutadorIdFiltro, Guid? candidatoIdFiltro, Guid? puestoIdFiltro, string? estadoFiltro, int page, int pageSize, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Postulacion?> ObtenerPostulacionEntidadAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PostulacionDto?> ObtenerPostulacionDtoAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<bool> ExistePostulacionAsync(Guid puestoId, Guid candidatoId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AgregarPostulacionAsync(Postulacion postulacion, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PaginadoDto<CandidatoDto>> ListarCandidatosAsync(Guid? empresaIdReclutador, Guid? reclutadorIdActual, int page, int pageSize, string? busqueda = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Candidato?> ObtenerCandidatoPorDocumentoAsync(string tipoDocumento, string numeroDocumento, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<bool> ExisteDocumentoCandidatoAsync(string tipoDocumento, string numeroDocumento, Guid? excluirId = null, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<CandidatoDto?> ObtenerCandidatoDtoAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<bool> CandidatoTienePostulacionEnEmpresaAsync(Guid candidatoId, Guid empresaId, Guid? reclutadorIdActual, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AgregarCandidatoAsync(Candidato candidato, CancellationToken ct = default) => throw new NotImplementedException();
        public Task DescartarCandidatoEnMemoriaAsync(Candidato candidato, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AsegurarVinculoCandidatoEmpresaAsync(Guid candidatoId, Guid reclutadorId, Guid? puestoId, DateTime fechaUtc, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PaginadoDto<TestRH.Domain.Especificaciones.FilaTableroConsulta>> ConsultarTableroAsync(TestRH.Domain.Especificaciones.ISpecification<TestRH.Domain.Especificaciones.FilaTableroConsulta>? especificacion, int page, int pageSize, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<PaginadoDto<SolicitudDerechosDto>> ListarSolicitudesDerechosAsync(Guid? candidatoIdFiltro, string? estadoFiltro, string? tipoFiltro, int page, int pageSize, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<SolicitudDerechos?> ObtenerSolicitudDerechosAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AgregarSolicitudDerechosAsync(SolicitudDerechos solicitud, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AnonimizarUsuarioDeCandidatoAsync(Guid usuarioId, Guid candidatoId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ConsentimientoExportadoDto>> ListarConsentimientosDeCandidatoAsync(Guid candidatoId, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<ReunionDto>> ListarReunionesAsync(Guid? empresaIdFiltro, Guid? reclutadorIdFiltro, Guid? candidatoIdFiltro, Guid? postulacionIdFiltro, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<Reunion?> ObtenerReunionConParticipantesAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task<ReunionDto?> ObtenerReunionDtoAsync(Guid id, CancellationToken ct = default) => throw new NotImplementedException();
        public Task AgregarReunionAsync(Reunion reunion, CancellationToken ct = default) => throw new NotImplementedException();
        public Task GuardarCambiosAsync(CancellationToken ct = default) => Task.CompletedTask;
    }
}
