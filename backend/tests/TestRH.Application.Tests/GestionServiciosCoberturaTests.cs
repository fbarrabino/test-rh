using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.Gestion;
using TestRH.Application.IA;
using TestRH.Application.Persistencia;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Especificaciones;
using TestRH.Domain.Gestion;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Tests;

public sealed class GestionServiciosCoberturaTests
{
    [Fact]
    public async Task GestionService_empresas_reclutadores_puestos_perfil_postulaciones_y_candidatos_cubre_casos_positivos_y_negativos()
    {
        var repo = new FakeGestionRepoMemoria();
        var identidad = new FakeIdentidadMemoria();
        var usuarioActual = new FakeUsuarioActual { Rol = Roles.Administrador, UsuarioId = Guid.NewGuid() };
        var auditoria = new FakeAuditoriaMemoria();
        var catalogo = new FakeCatalogoInstrumentos();
        var uow = new FakeUowMemoria();

        var servicio = new GestionService(repo, identidad, usuarioActual, auditoria, catalogo, uow, TimeProvider.System);

        // 1. Empresas: validaciones, creacion con cuenta, duplicado, edicion, cambio de estado
        var errEmp = await servicio.CrearEmpresaAsync(new GuardarEmpresaRequest("", "cuit-malo"));
        Assert.False(errEmp.Exito);

        var cuitA = Empresa.FormatearConDigitoVerificador("30", "71234567");
        var errSinPass = await servicio.CrearEmpresaAsync(new GuardarEmpresaRequest("Empresa A", cuitA, "cuenta@empa.com", null));
        Assert.False(errSinPass.Exito);

        var okEmp = await servicio.CrearEmpresaAsync(new GuardarEmpresaRequest("Empresa A", cuitA, "cuenta@empa.com", "Clave1234"));
        Assert.True(okEmp.Exito);
        var empId = okEmp.Valor!.Id;

        var dupEmp = await servicio.CrearEmpresaAsync(new GuardarEmpresaRequest("Otra", cuitA));
        Assert.False(dupEmp.Exito);

        Assert.NotNull(await servicio.ObtenerEmpresaAsync(empId));
        Assert.Single((await servicio.ListarEmpresasAsync(1, 10)).Items);

        var editEmp = await servicio.EditarEmpresaAsync(empId, new GuardarEmpresaRequest("Empresa A Editada", cuitA));
        Assert.True(editEmp.Exito);

        var bajaEmp = await servicio.CambiarEstadoEmpresaAsync(empId, false);
        Assert.False(bajaEmp.Valor!.Activa);

        // No permite crear reclutador ni puesto en empresa inactiva
        var recEnInactiva = await servicio.CrearReclutadorAsync(new CrearReclutadorRequest(empId, "Ana", "Paz", "ana@empa.com", "Clave1234"));
        Assert.False(recEnInactiva.Exito);

        var puestoEnInactiva = await servicio.CrearPuestoAsync(new CrearPuestoRequest(empId, "Dev", "Backend"));
        Assert.False(puestoEnInactiva.Exito);

        await servicio.CambiarEstadoEmpresaAsync(empId, true);

        // 2. Reclutadores: validacion, alta, edicion, cambio estado y aislamiento 404
        var errRec = await servicio.CrearReclutadorAsync(new CrearReclutadorRequest(empId, "", "", "invalido", ""));
        Assert.False(errRec.Exito);

        var okRec = await servicio.CrearReclutadorAsync(new CrearReclutadorRequest(empId, "Ana", "Paz", "ana@empa.com", "Clave1234"));
        Assert.True(okRec.Exito);
        var recId = okRec.Valor!.Id;

        Assert.True((await servicio.ObtenerReclutadorAsync(recId)).Exito);
        Assert.True((await servicio.EditarReclutadorAsync(recId, new EditarReclutadorRequest("Ana Maria", "Paz"))).Exito);
        Assert.True((await servicio.CambiarEstadoReclutadorAsync(recId, false)).Exito);
        await servicio.CambiarEstadoReclutadorAsync(recId, true);

        // Simular otro reclutador de otra empresa -> 404
        usuarioActual.Rol = Roles.Empresa;
        usuarioActual.EmpresaId = Guid.NewGuid();
        Assert.True((await servicio.ObtenerReclutadorAsync(recId)).NoEncontrado);
        Assert.True((await servicio.EditarReclutadorAsync(recId, new EditarReclutadorRequest("X", "Y"))).NoEncontrado);
        Assert.True((await servicio.CambiarEstadoReclutadorAsync(recId, false)).NoEncontrado);

        // Volver a Empresa A
        usuarioActual.EmpresaId = empId;
        Assert.Single((await servicio.ListarReclutadoresAsync(1, 10)).Items);

        // 3. Puestos y Perfil Requerido (C-2 y C-3)
        var errPuesto = await servicio.CrearPuestoAsync(new CrearPuestoRequest(null, "", ""));
        Assert.False(errPuesto.Exito);

        var okPuesto = await servicio.CrearPuestoAsync(new CrearPuestoRequest(null, "Analista Funcional", "Relevamiento"));
        Assert.True(okPuesto.Exito);
        var puestoId = okPuesto.Valor!.Id;

        Assert.True((await servicio.ObtenerPuestoAsync(puestoId)).Exito);
        Assert.True((await servicio.EditarPuestoAsync(puestoId, new EditarPuestoRequest("Analista Sr", "Relevamiento y diseño"))).Exito);
        Assert.Single((await servicio.ListarPuestosAsync(1, 10)).Items);

        // Perfil requerido con errores y valido
        var errPerfil = await servicio.GuardarPerfilPuestoAsync(puestoId, [
            new PuestoDimensionDto("", "", 1, 2),
            new PuestoDimensionDto("CPS-FICT", "TRAB_EQUIPO", 9, 4),
            new PuestoDimensionDto("CPS-FICT", "NO_EXISTE", 2, 5),
        ]);
        Assert.False(errPerfil.Exito);

        var okPerfil = await servicio.GuardarPerfilPuestoAsync(puestoId, [
            new PuestoDimensionDto("CPS-FICT", "TRAB_EQUIPO", 4, 8),
        ]);
        Assert.True(okPerfil.Exito);
        Assert.Single((await servicio.ObtenerPerfilPuestoAsync(puestoId)).Valor!);
        Assert.Single(await servicio.ObtenerPorPuestoAsync(puestoId));

        IPostulacionLectura c2 = servicio;
        Assert.NotNull(await c2.ObtenerPuestoAsync(puestoId));

        // 4. Candidatos y Postulaciones
        usuarioActual.Rol = Roles.Reclutador;
        usuarioActual.ReclutadorId = recId;

        var errCand = await servicio.CrearOVincularCandidatoAsync(new CrearCandidatoRequest("", "", "mal", null, "DNI", null));
        Assert.False(errCand.Exito);

        var okCand = await servicio.CrearOVincularCandidatoAsync(new CrearCandidatoRequest(
            "Juan", "Perez", "juan@test.com", "Clave1234", "DNI", "35111222", "1144445555"));
        Assert.True(okCand.Exito);
        var candId = okCand.Valor!.Id;

        // Reutilización por documento existente (D-06)
        var vincCand = await servicio.CrearOVincularCandidatoAsync(new CrearCandidatoRequest(
            "Juan", "Perez", "otro@test.com", null, "DNI", "35111222", null));
        Assert.Equal(candId, vincCand.Valor!.Id);

        Assert.True((await servicio.ObtenerCandidatoAsync(candId)).Exito);
        Assert.True((await servicio.EditarCandidatoAsync(candId, new EditarCandidatoRequest("Juan C.", "Perez", "DNI", "35111222", "1199990000"))).Exito);
        Assert.Single((await servicio.ListarCandidatosAsync(1, 10)).Items);

        // Postulaciones explicitas y transiciones
        var okPost = await servicio.CrearPostulacionAsync(new CrearPostulacionRequest(puestoId, candId, recId));
        Assert.True(okPost.Exito);
        var postId = okPost.Valor!.Id;

        // Duplicada -> fallo
        Assert.False((await servicio.CrearPostulacionAsync(new CrearPostulacionRequest(puestoId, candId, recId))).Exito);

        Assert.True((await servicio.ObtenerPostulacionAsync(postId)).Exito);
        Assert.True((await servicio.CambiarEstadoPostulacionAsync(postId, Postulacion.EnEvaluacion)).Exito);
        Assert.True((await servicio.CambiarEstadoPostulacionAsync(postId, Postulacion.Cerrada)).Exito);
        Assert.False((await servicio.CambiarEstadoPostulacionAsync(postId, Postulacion.EnEvaluacion)).Exito);

        Assert.NotNull(await c2.ObtenerAsync(postId));
        Assert.NotEmpty((await servicio.ListarPostulacionesAsync(1, 10, puestoId, candId, Postulacion.Cerrada)).Items);

        // No se puede eliminar fisicamente un puesto con postulaciones
        Assert.False((await servicio.EliminarPuestoAsync(puestoId)).Exito);
        Assert.True((await servicio.CambiarEstadoPuestoAsync(puestoId, false)).Exito);

        // 5. TableroService, DerechosDatosService y ReunionesService sobre el mismo repositorio en memoria
        var estadoEval = new FakeEstadoEvaluacionLectura();
        var tablero = new TableroService(repo, usuarioActual, estadoEval);
        var resTablero = await tablero.ConsultarAsync(new FiltroTableroRequest(1, 10, puestoId, "Juan", Postulacion.Cerrada));
        Assert.Single(resTablero.Items);

        // ReunionesService
        var obs = new List<EventoReunion>();
        var publicador = new PublicadorEventosReunion([new FakeObs(obs)]);
        var reuniones = new ReunionesService(repo, usuarioActual, auditoria, uow, publicador);

        var okReunion = await reuniones.CrearAsync(new CrearReunionRequest(postId, DateTime.UtcNow.AddDays(1), ModalidadesReunion.Virtual));
        Assert.True(okReunion.Exito);
        Assert.Single((await reuniones.ListarAsync(postId)).Valor!);
        Assert.True((await reuniones.ReprogramarAsync(okReunion.Valor!.Id, new EditarReunionRequest(DateTime.UtcNow.AddDays(2), ModalidadesReunion.Presencial))).Exito);
        Assert.True((await reuniones.CancelarAsync(okReunion.Valor.Id)).Exito);
        Assert.Equal(3, obs.Count);

        // DerechosDatosService
        usuarioActual.Rol = Roles.Candidato;
        usuarioActual.CandidatoId = candId;
        var derechos = new DerechosDatosService(repo, usuarioActual, auditoria, estadoEval, uow, TimeProvider.System);

        var exp = await derechos.ExportarMisDatosAsync();
        Assert.True(exp.Exito);

        var solRect = await derechos.CrearSolicitudAsync(new CrearSolicitudDerechosRequest(TiposSolicitudDerechos.Rectificacion, "Actualizar"));
        Assert.True(solRect.Exito);
        Assert.Single((await derechos.ListarSolicitudesAsync(1, 10)).Items);

        usuarioActual.Rol = Roles.Administrador;
        Assert.True((await derechos.ResolverSolicitudAsync(solRect.Valor!.Id, new ResolverSolicitudDerechosRequest(EstadosSolicitudDerechos.EnRevision, "Revisando"))).Exito);
        Assert.True((await derechos.ResolverSolicitudAsync(solRect.Valor.Id, new ResolverSolicitudDerechosRequest(
            EstadosSolicitudDerechos.Resuelta,
            "Aplicado",
            new DatosRectificacionDto("Juan Rect", "Perez", "DNI", "35111222", "1122223333")))).Exito);

        usuarioActual.Rol = Roles.Candidato;
        var solSup = await derechos.CrearSolicitudAsync(new CrearSolicitudDerechosRequest(TiposSolicitudDerechos.Supresion, "Suprimir"));
        usuarioActual.Rol = Roles.Administrador;
        Assert.True((await derechos.ResolverSolicitudAsync(solSup.Valor!.Id, new ResolverSolicitudDerechosRequest(EstadosSolicitudDerechos.Resuelta, "Anonimizado"))).Exito);
    }

    private sealed class FakeObs(List<EventoReunion> lista) : IObservadorReunion
    {
        public Task ManejarAsync(EventoReunion evento, CancellationToken ct = default)
        {
            lista.Add(evento);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUsuarioActual : ICurrentUser
    {
        public Guid? UsuarioId { get; set; }
        public string? Rol { get; set; }
        public Guid? EmpresaId { get; set; }
        public Guid? ReclutadorId { get; set; }
        public Guid? CandidatoId { get; set; }
        public bool EstaAutenticado => UsuarioId is not null;
    }

    private sealed class FakeAuditoriaMemoria : IAuditoriaRegistro
    {
        public Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default) =>
            Task.CompletedTask;
    }

    private sealed class FakeUowMemoria : IUnidadDeTrabajo
    {
        public Task EjecutarAsync(Func<CancellationToken, Task> operacion, CancellationToken ct = default) => operacion(ct);
    }

    private sealed class FakeCatalogoInstrumentos : ICatalogoInstrumentos
    {
        public Task<IReadOnlyList<InstrumentoCatalogoDto>> ListarCatalogoVigenteAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<InstrumentoCatalogoDto>>([
                new InstrumentoCatalogoDto(Guid.NewGuid(), "CPS-FICT", "Ficticio", 1, [new DimensionCatalogoDto("TRAB_EQUIPO", "Equipo")]),
            ]);

        public Task<bool> ExisteDimensionVigenteAsync(string instrumentoCodigo, string dimensionCodigo, CancellationToken ct = default) =>
            Task.FromResult(instrumentoCodigo == "CPS-FICT" && dimensionCodigo == "TRAB_EQUIPO");
    }

    private sealed class FakeEstadoEvaluacionLectura : IEstadoEvaluacionLectura
    {
        public Task<IReadOnlyList<EstadoEvaluacionPostulacionDto>> ObtenerPorPostulacionAsync(Guid postulacionId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<EstadoEvaluacionPostulacionDto>>([
                new EstadoEvaluacionPostulacionDto(Guid.NewGuid(), postulacionId, EstadosEvaluacion.Corregida, DateTime.UtcNow, DateTime.UtcNow, DateTime.UtcNow, DateTime.UtcNow, false),
            ]);

        public Task<Guid?> ObtenerPostulacionDeEvaluacionAsync(Guid evaluacionId, CancellationToken ct = default) =>
            Task.FromResult<Guid?>(null);
    }

    private sealed class FakeIdentidadMemoria : IIdentidadService
    {
        public Task<ResultadoCreacion> RegistrarCandidatoAsync(string email, string password, string nombre, string apellido, CancellationToken ct) =>
            CrearCuentaConRolAsync(email, password, Roles.Candidato, ct);

        public Task<ResultadoCreacion> RegistrarReclutadorAsync(string email, string password, string nombre, string apellido, CancellationToken ct) =>
            CrearCuentaConRolAsync(email, password, Roles.Reclutador, ct);

        public Task<ResultadoCreacion> CrearCuentaConRolAsync(string email, string password, string rol, CancellationToken ct) =>
            Task.FromResult(new ResultadoCreacion(new UsuarioDto(Guid.NewGuid(), email, rol, null), []));

        public Task<UsuarioDto?> ValidarCredencialesAsync(string email, string password, CancellationToken ct) =>
            Task.FromResult<UsuarioDto?>(null);

        public Task<UsuarioDto?> ObtenerAsync(Guid usuarioId, CancellationToken ct) =>
            Task.FromResult<UsuarioDto?>(null);
    }

    private sealed class FakeGestionRepoMemoria : IGestionRepositorio
    {
        private readonly List<Empresa> empresas = [];
        private readonly List<(Reclutador Rec, string Email)> reclutadores = [];
        private readonly List<Puesto> puestos = [];
        private readonly List<Candidato> candidatos = [];
        private readonly List<Postulacion> postulaciones = [];
        private readonly List<ConsentimientoInformado> consentimientos = [];
        private readonly List<SolicitudDerechos> solicitudes = [];
        private readonly List<Reunion> reuniones = [];

        public Task<PaginadoDto<EmpresaDto>> ListarEmpresasAsync(int page, int pageSize, bool incluirInactivas, string? busqueda = null, CancellationToken ct = default)
        {
            var items = empresas.Where(e => incluirInactivas || e.Activa)
                .Select(e => new EmpresaDto(e.Id, e.RazonSocial, e.Cuit, e.Activa, e.FechaAlta, e.UsuarioId))
                .ToList();
            return Task.FromResult(new PaginadoDto<EmpresaDto>(items, items.Count, page, pageSize));
        }

        public Task<Empresa?> ObtenerEmpresaAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(empresas.FirstOrDefault(e => e.Id == id));

        public Task<bool> ExisteCuitEmpresaAsync(string cuitNormalizado, Guid? excluirId = null, CancellationToken ct = default) =>
            Task.FromResult(empresas.Any(e => e.Cuit == cuitNormalizado && e.Id != excluirId));

        public Task AgregarEmpresaAsync(Empresa empresa, CancellationToken ct = default)
        {
            empresas.Add(empresa);
            return Task.CompletedTask;
        }

        public Task<PaginadoDto<ReclutadorDto>> ListarReclutadoresAsync(Guid? empresaIdFiltro, int page, int pageSize, bool incluirInactivos, string? busqueda = null, CancellationToken ct = default)
        {
            var items = reclutadores
                .Where(x => (empresaIdFiltro == null || x.Rec.EmpresaId == empresaIdFiltro) && (incluirInactivos || x.Rec.Activo))
                .Select(x => new ReclutadorDto(x.Rec.Id, x.Rec.EmpresaId, "Empresa", x.Rec.Nombre, x.Rec.Apellido, x.Email, x.Rec.Activo))
                .ToList();
            return Task.FromResult(new PaginadoDto<ReclutadorDto>(items, items.Count, page, pageSize));
        }

        public Task<Reclutador?> ObtenerReclutadorAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(reclutadores.Select(x => x.Rec).FirstOrDefault(r => r.Id == id));

        public Task<Reclutador?> ObtenerReclutadorPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default) =>
            Task.FromResult(reclutadores.Select(x => x.Rec).FirstOrDefault(r => r.UsuarioId == usuarioId));

        public Task<ReclutadorDto?> ObtenerReclutadorDtoAsync(Guid id, CancellationToken ct = default)
        {
            var item = reclutadores.FirstOrDefault(x => x.Rec.Id == id);
            return Task.FromResult(item.Rec is null ? null : new ReclutadorDto(item.Rec.Id, item.Rec.EmpresaId, "Empresa", item.Rec.Nombre, item.Rec.Apellido, item.Email, item.Rec.Activo));
        }

        public Task AgregarReclutadorAsync(Reclutador reclutador, CancellationToken ct = default)
        {
            reclutadores.Add((reclutador, "rec@test.com"));
            return Task.CompletedTask;
        }

        public Task<PaginadoDto<ReclutadorIndependienteDto>> ListarReclutadoresIndependientesAsync(int page, int pageSize, string? busqueda = null, CancellationToken ct = default) =>
            Task.FromResult(new PaginadoDto<ReclutadorIndependienteDto>([], 0, page, pageSize));

        public Task<UsuarioReclutadorParaVincular?> ObtenerUsuarioReclutadorParaVincularAsync(Guid usuarioId, CancellationToken ct = default) =>
            Task.FromResult<UsuarioReclutadorParaVincular?>(null);

        public Task<PaginadoDto<PuestoDto>> ListarPuestosAsync(Guid? empresaIdFiltro, int page, int pageSize, bool incluirInactivos, string? busqueda = null, CancellationToken ct = default)
        {
            var items = puestos
                .Where(p => (empresaIdFiltro == null || p.EmpresaId == empresaIdFiltro) && (incluirInactivos || p.Activo))
                .Select(p => new PuestoDto(p.Id, p.EmpresaId, "Empresa", p.Titulo, p.Descripcion, p.Activo, p.Dimensiones.Count))
                .ToList();
            return Task.FromResult(new PaginadoDto<PuestoDto>(items, items.Count, page, pageSize));
        }

        public Task<Puesto?> ObtenerPuestoConPerfilAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(puestos.FirstOrDefault(p => p.Id == id));

        public Task<PuestoDto?> ObtenerPuestoDtoAsync(Guid id, CancellationToken ct = default)
        {
            var p = puestos.FirstOrDefault(x => x.Id == id);
            return Task.FromResult(p is null ? null : new PuestoDto(p.Id, p.EmpresaId, "Empresa", p.Titulo, p.Descripcion, p.Activo, p.Dimensiones.Count));
        }

        public Task<bool> PuestoTienePostulacionesAsync(Guid puestoId, CancellationToken ct = default) =>
            Task.FromResult(postulaciones.Any(p => p.PuestoId == puestoId));

        public Task AgregarPuestoAsync(Puesto puesto, CancellationToken ct = default)
        {
            puestos.Add(puesto);
            return Task.CompletedTask;
        }

        public Task EliminarPuestoAsync(Puesto puesto, CancellationToken ct = default)
        {
            puestos.Remove(puesto);
            return Task.CompletedTask;
        }

        public Task ReemplazarPerfilPuestoAsync(Puesto puesto, IReadOnlyList<(string InstrumentoCodigo, string DimensionCodigo, decimal ValorMin, decimal ValorMax)> nuevasDimensiones, CancellationToken ct = default)
        {
            puesto.ReemplazarPerfil(nuevasDimensiones);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<PuestoDimensionDto>> ObtenerPerfilPuestoAsync(Guid puestoId, CancellationToken ct = default)
        {
            var p = puestos.FirstOrDefault(x => x.Id == puestoId);
            IReadOnlyList<PuestoDimensionDto> res = p is null
                ? []
                : p.Dimensiones.Select(d => new PuestoDimensionDto(d.InstrumentoCodigo, d.DimensionCodigo, d.ValorMin, d.ValorMax)).ToList();
            return Task.FromResult(res);
        }

        public Task<PostulacionLecturaDto?> ObtenerPostulacionLecturaAsync(Guid postulacionId, CancellationToken ct = default)
        {
            var post = postulaciones.FirstOrDefault(p => p.Id == postulacionId);
            if (post is null) return Task.FromResult<PostulacionLecturaDto?>(null);
            var empId = puestos.FirstOrDefault(p => p.Id == post.PuestoId)?.EmpresaId;
            return Task.FromResult<PostulacionLecturaDto?>(new PostulacionLecturaDto(post.Id, post.PuestoId, empId, post.CandidatoId, post.ReclutadorId, post.Estado));
        }

        public Task<PuestoLecturaDto?> ObtenerPuestoLecturaAsync(Guid puestoId, CancellationToken ct = default)
        {
            var p = puestos.FirstOrDefault(x => x.Id == puestoId);
            return Task.FromResult(p is null ? null : new PuestoLecturaDto(p.Id, p.EmpresaId, p.Activo));
        }

        public Task<PaginadoDto<PostulacionDto>> ListarPostulacionesAsync(Guid? empresaIdFiltro, Guid? reclutadorIdFiltro, Guid? candidatoIdFiltro, Guid? puestoIdFiltro, string? estadoFiltro, int page, int pageSize, CancellationToken ct = default)
        {
            var items = postulaciones
                .Where(p => (candidatoIdFiltro == null || p.CandidatoId == candidatoIdFiltro) &&
                            (puestoIdFiltro == null || p.PuestoId == puestoIdFiltro) &&
                            (string.IsNullOrEmpty(estadoFiltro) || p.Estado == estadoFiltro))
                .Select(APostDto)
                .ToList();
            return Task.FromResult(new PaginadoDto<PostulacionDto>(items, items.Count, page, pageSize));
        }

        public Task<Postulacion?> ObtenerPostulacionEntidadAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(postulaciones.FirstOrDefault(p => p.Id == id));

        public Task<PostulacionDto?> ObtenerPostulacionDtoAsync(Guid id, CancellationToken ct = default)
        {
            var p = postulaciones.FirstOrDefault(x => x.Id == id);
            return Task.FromResult(p is null ? null : APostDto(p));
        }

        public Task<bool> ExistePostulacionAsync(Guid puestoId, Guid candidatoId, CancellationToken ct = default) =>
            Task.FromResult(postulaciones.Any(p => p.PuestoId == puestoId && p.CandidatoId == candidatoId));

        public Task AgregarPostulacionAsync(Postulacion postulacion, CancellationToken ct = default)
        {
            postulaciones.Add(postulacion);
            return Task.CompletedTask;
        }

        public Task<PaginadoDto<CandidatoDto>> ListarCandidatosAsync(Guid? empresaIdReclutador, Guid? reclutadorIdActual, int page, int pageSize, string? busqueda = null, CancellationToken ct = default)
        {
            var items = candidatos.Where(c => !c.Anonimizado).Select(ACandDto).ToList();
            return Task.FromResult(new PaginadoDto<CandidatoDto>(items, items.Count, page, pageSize));
        }

        public Task<Candidato?> ObtenerCandidatoAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(candidatos.FirstOrDefault(c => c.Id == id));

        public Task<Candidato?> ObtenerCandidatoPorUsuarioAsync(Guid usuarioId, CancellationToken ct = default) =>
            Task.FromResult(candidatos.FirstOrDefault(c => c.UsuarioId == usuarioId));

        public Task<Candidato?> ObtenerCandidatoPorDocumentoAsync(string tipoDocumento, string numeroDocumento, CancellationToken ct = default) =>
            Task.FromResult(candidatos.FirstOrDefault(c => !c.Anonimizado && c.TipoDocumento == tipoDocumento && c.NumeroDocumento == numeroDocumento));

        public Task<bool> ExisteDocumentoCandidatoAsync(string tipoDocumento, string numeroDocumento, Guid? excluirId = null, CancellationToken ct = default) =>
            Task.FromResult(candidatos.Any(c => !c.Anonimizado && c.TipoDocumento == tipoDocumento && c.NumeroDocumento == numeroDocumento && c.Id != excluirId));

        public Task<CandidatoDto?> ObtenerCandidatoDtoAsync(Guid id, CancellationToken ct = default)
        {
            var c = candidatos.FirstOrDefault(x => x.Id == id);
            return Task.FromResult(c is null ? null : ACandDto(c));
        }

        public Task<bool> CandidatoTienePostulacionEnEmpresaAsync(Guid candidatoId, Guid empresaId, Guid? reclutadorIdActual, CancellationToken ct = default) =>
            Task.FromResult(postulaciones.Any(p => p.CandidatoId == candidatoId));

        public Task AgregarCandidatoAsync(Candidato candidato, CancellationToken ct = default)
        {
            candidatos.Add(candidato);
            return Task.CompletedTask;
        }

        public Task DescartarCandidatoEnMemoriaAsync(Candidato candidato, CancellationToken ct = default)
        {
            candidatos.Remove(candidato);
            return Task.CompletedTask;
        }

        public Task AsegurarVinculoCandidatoEmpresaAsync(Guid candidatoId, Guid reclutadorId, Guid? puestoId, DateTime fechaUtc, CancellationToken ct = default)
        {
            var pid = puestoId ?? Bateria.PuestoGeneralId;
            if (!postulaciones.Any(p => p.CandidatoId == candidatoId && p.PuestoId == pid))
                postulaciones.Add(Postulacion.Crear(pid, candidatoId, reclutadorId, fechaUtc));
            return Task.CompletedTask;
        }

        public Task<ConsentimientoInformado?> ObtenerConsentimientoVigenteAsync(Guid candidatoId, string versionTexto, CancellationToken ct = default) =>
            Task.FromResult(consentimientos.LastOrDefault(c => c.CandidatoId == candidatoId && c.VersionTexto == versionTexto));

        public Task AgregarConsentimientoAsync(ConsentimientoInformado consentimiento, CancellationToken ct = default)
        {
            consentimientos.Add(consentimiento);
            return Task.CompletedTask;
        }

        public Task<PaginadoDto<FilaTableroConsulta>> ConsultarTableroAsync(ISpecification<FilaTableroConsulta>? especificacion, int page, int pageSize, CancellationToken ct = default)
        {
            var proyeccion = postulaciones.Select(p =>
            {
                var puesto = puestos.FirstOrDefault(x => x.Id == p.PuestoId);
                var cand = candidatos.First(x => x.Id == p.CandidatoId);
                return new FilaTableroConsulta
                {
                    PostulacionId = p.Id,
                    PuestoId = p.PuestoId,
                    PuestoTitulo = puesto?.Titulo ?? "General",
                    EmpresaId = puesto?.EmpresaId ?? Guid.Empty,
                    EmpresaRazonSocial = "Empresa A",
                    CandidatoId = cand.Id,
                    CandidatoNombre = cand.Nombre ?? "",
                    CandidatoApellido = cand.Apellido ?? "",
                    CandidatoEmail = "cand@test.com",
                    CandidatoDocumento = cand.NumeroDocumento ?? "",
                    ReclutadorId = p.ReclutadorId,
                    EstadoPostulacion = p.Estado,
                    FechaAlta = p.FechaAlta,
                };
            }).AsQueryable();

            if (especificacion is not null)
                proyeccion = proyeccion.Where(especificacion.Criterio);

            var lista = proyeccion.ToList();
            return Task.FromResult(new PaginadoDto<FilaTableroConsulta>(lista, lista.Count, page, pageSize));
        }

        public Task<PaginadoDto<SolicitudDerechosDto>> ListarSolicitudesDerechosAsync(Guid? candidatoIdFiltro, string? estadoFiltro, string? tipoFiltro, int page, int pageSize, CancellationToken ct = default)
        {
            var items = solicitudes
                .Where(s => candidatoIdFiltro == null || s.CandidatoId == candidatoIdFiltro)
                .Select(s => new SolicitudDerechosDto(s.Id, s.CandidatoId, s.Tipo, s.Estado, s.FechaSolicitud, s.CalcularFechaVencimientoLegal(), s.FechaResolucion, s.Observaciones))
                .ToList();
            return Task.FromResult(new PaginadoDto<SolicitudDerechosDto>(items, items.Count, page, pageSize));
        }

        public Task<SolicitudDerechos?> ObtenerSolicitudDerechosAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(solicitudes.FirstOrDefault(s => s.Id == id));

        public Task AgregarSolicitudDerechosAsync(SolicitudDerechos solicitud, CancellationToken ct = default)
        {
            solicitudes.Add(solicitud);
            return Task.CompletedTask;
        }

        public Task AnonimizarUsuarioDeCandidatoAsync(Guid usuarioId, Guid candidatoId, CancellationToken ct = default) =>
            Task.CompletedTask;

        public Task<IReadOnlyList<ConsentimientoExportadoDto>> ListarConsentimientosDeCandidatoAsync(Guid candidatoId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ConsentimientoExportadoDto>>([]);

        public Task<IReadOnlyList<ReunionDto>> ListarReunionesAsync(Guid? empresaIdFiltro, Guid? reclutadorIdFiltro, Guid? candidatoIdFiltro, Guid? postulacionIdFiltro, CancellationToken ct = default)
        {
            IReadOnlyList<ReunionDto> items = reuniones
                .Where(r => postulacionIdFiltro == null || r.PostulacionId == postulacionIdFiltro)
                .Select(r => new ReunionDto(r.Id, r.PostulacionId, "Puesto", "Candidato", r.FechaHora, r.Modalidad, r.Estado, r.Participantes.Select(p => p.UsuarioId).ToList()))
                .ToList();
            return Task.FromResult(items);
        }

        public Task<Reunion?> ObtenerReunionConParticipantesAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(reuniones.FirstOrDefault(r => r.Id == id));

        public Task<ReunionDto?> ObtenerReunionDtoAsync(Guid id, CancellationToken ct = default)
        {
            var r = reuniones.FirstOrDefault(x => x.Id == id);
            return Task.FromResult(r is null ? null : new ReunionDto(r.Id, r.PostulacionId, "Puesto", "Candidato", r.FechaHora, r.Modalidad, r.Estado, r.Participantes.Select(p => p.UsuarioId).ToList()));
        }

        public Task AgregarReunionAsync(Reunion reunion, CancellationToken ct = default)
        {
            reuniones.Add(reunion);
            return Task.CompletedTask;
        }

        public Task GuardarCambiosAsync(CancellationToken ct = default) => Task.CompletedTask;

        private CandidatoDto ACandDto(Candidato c) =>
            new(c.Id, c.UsuarioId, "cand@test.com", c.Nombre, c.Apellido, c.TipoDocumento, c.NumeroDocumento, c.Telefono, c.Anonimizado);

        private PostulacionDto APostDto(Postulacion p)
        {
            var puesto = puestos.FirstOrDefault(x => x.Id == p.PuestoId);
            var cand = candidatos.FirstOrDefault(x => x.Id == p.CandidatoId);
            return new PostulacionDto(p.Id, p.PuestoId, puesto?.Titulo ?? "General", puesto?.EmpresaId ?? Guid.Empty, "Empresa", p.CandidatoId, cand?.Nombre ?? "", cand?.Apellido ?? "", "cand@test.com", p.ReclutadorId, p.Estado, p.FechaAlta);
        }
    }
}
