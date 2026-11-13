using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Domain;
using TestRH.Domain.Auditoria;

namespace TestRH.Application.Tests;

// Datos ficticios.
public class BitacoraAuditoriaTests
{
    private static readonly DateTime FechaFija = new(2026, 11, 12, 18, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("Intento de alta con correo persona.ficticia@example.com", "CorreoElectronico")]
    [InlineData("Documento ingresado 35.123.456 en formulario", "Documento")]
    [InlineData("CUIT ingresado 20-35123456-9 en empresa", "Documento")]
    [InlineData("Teléfono de contacto +54 11 4567-8901", "Telefono")]
    [InlineData("Número de documento 35123456 sin puntos", "DocumentoOTelefono")]
    public void Crear_rechaza_detalle_con_datos_personales_y_no_incluye_el_dato_en_el_mensaje(
        string detalleConPii,
        string tipoEsperado)
    {
        var ex = Assert.Throws<DetalleAuditoriaConDatosPersonalesException>(() =>
            BitacoraAuditoria.Crear(Guid.NewGuid(), FechaFija, AccionesAuditoria.Creacion, "Candidato", Guid.NewGuid(), detalleConPii));

        Assert.Equal(tipoEsperado, ex.TipoDatoDetectado);
        Assert.DoesNotContain("persona.ficticia@example.com", ex.Message);
        Assert.DoesNotContain("35123456", ex.Message);
        Assert.DoesNotContain("35.123.456", ex.Message);
        Assert.DoesNotContain("4567-8901", ex.Message);
    }

    [Fact]
    public void Crear_admite_uuids_fechas_iso_y_metadatos_sin_datos_personales()
    {
        var entidadId = Guid.NewGuid();
        var otraReferencia = Guid.NewGuid();
        var detalle = $"Estado=Evaluada; Puntajes=12; Ref={otraReferencia}; Fecha=2026-11-12T18:00:00Z";

        var entrada = BitacoraAuditoria.Crear(
            Guid.NewGuid(),
            FechaFija,
            AccionesAuditoria.EvaluacionEnviadaYCorregida,
            "Evaluacion",
            entidadId,
            detalle);

        Assert.Equal(entidadId, entrada.EntidadId);
        Assert.Equal(detalle, entrada.Detalle);
    }

    [Fact]
    public async Task AuditoriaService_toma_usuario_actual_y_reloj_al_registrar()
    {
        var usuarioId = Guid.NewGuid();
        var entidadId = Guid.NewGuid();
        var reloj = new RelojFijo(new DateTimeOffset(FechaFija));
        var repo = new RepoFalso();
        var servicio = new AuditoriaService(repo, new UsuarioActualFalso(usuarioId), reloj);

        await servicio.RegistrarAsync(AccionesAuditoria.Modificacion, "Puesto", entidadId, "Dimensiones=4");

        var guardada = Assert.Single(repo.Entradas);
        Assert.Equal(usuarioId, guardada.UsuarioId);
        Assert.Equal(FechaFija, guardada.FechaHora);
        Assert.Equal(AccionesAuditoria.Modificacion, guardada.Accion);
        Assert.Equal("Puesto", guardada.Entidad);
        Assert.Equal(entidadId, guardada.EntidadId);
        Assert.Equal("Dimensiones=4", guardada.Detalle);
    }

    [Fact]
    public void Repositorio_de_auditoria_es_de_solo_insercion_y_consulta()
    {
        var metodos = typeof(IAuditoriaRepositorio).GetMethods().Select(m => m.Name).OrderBy(n => n).ToArray();
        Assert.Equal(["ConsultarAsync", "InsertarAsync"], metodos);
    }

    private sealed class UsuarioActualFalso(Guid? usuarioId) : ICurrentUser
    {
        public Guid? UsuarioId => usuarioId;
        public string? Rol => Roles.Administrador;
        public Guid? EmpresaId => null;
        public Guid? ReclutadorId => null;
        public Guid? CandidatoId => null;
        public bool EstaAutenticado => usuarioId is not null;
    }

    private sealed class RelojFijo(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }

    private sealed class RepoFalso : IAuditoriaRepositorio
    {
        public List<BitacoraAuditoria> Entradas { get; } = [];

        public Task InsertarAsync(BitacoraAuditoria entrada, CancellationToken ct = default)
        {
            Entradas.Add(entrada);
            return Task.CompletedTask;
        }

        public Task<PaginadoAuditoriaDto> ConsultarAsync(FiltroAuditoriaDto filtro, CancellationToken ct = default) =>
            Task.FromResult(new PaginadoAuditoriaDto([], 0, filtro.Page, filtro.PageSize));
    }
}
