using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using TestRH.Application.IA;
using TestRH.Domain.IA;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

// Datos ficticios.
public class SolicitudIARepositorioTests
{
    private static readonly Guid EvaluacionId = Guid.Parse("00000000-0000-0000-0000-0000000000e1");
    private static readonly DateTime Base = new(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc);
    private readonly DbContextOptions<AppDbContext> opciones =
        new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase($"solicitudes-{Guid.NewGuid()}").Options;

    private static SolicitudIARegistro Solicitud(
        string resultado, DateTime fecha, int duracionMs = 850, TipoSalidaIA tipo = TipoSalidaIA.InformePerfil) =>
        new(Guid.NewGuid(), EvaluacionId, tipo, fecha, resultado, "modelo-ficticio", duracionMs);

    private static SolicitudIARepositorio Repositorio(AppDbContext db, ILogger<SolicitudIARepositorio>? log = null) =>
        new(db, log ?? NullLogger<SolicitudIARepositorio>.Instance);

    [Fact]
    public async Task Registra_cada_solicitud_con_sus_metadatos()
    {
        var registrada = Solicitud(ResultadosSolicitudIA.Exitosa, Base);
        await using (var db = new AppDbContext(opciones)) await Repositorio(db).RegistrarAsync(registrada);

        await using var otro = new AppDbContext(opciones);
        var fila = await otro.SolicitudesIA.SingleAsync();

        Assert.Equal(
            (registrada.Id, registrada.EvaluacionId, "InformePerfil", registrada.FechaHora, registrada.Resultado, registrada.ModeloVersion, registrada.DuracionMs),
            (fila.Id, fila.EvaluacionId, fila.Tipo, fila.FechaHora, fila.Resultado, fila.ModeloVersion, fila.DuracionMs));
    }

    [Theory]
    [InlineData(ResultadosSolicitudIA.Exitosa)]
    [InlineData(ResultadosSolicitudIA.Error)]
    [InlineData(ResultadosSolicitudIA.Timeout)]
    [InlineData(ResultadosSolicitudIA.ProveedorNoDisponible)]
    public async Task Una_solicitud_exitosa_y_cada_tipo_de_fallo_quedan_con_su_resultado(string resultado)
    {
        await using (var db = new AppDbContext(opciones)) await Repositorio(db).RegistrarAsync(Solicitud(resultado, Base));

        await using var otro = new AppDbContext(opciones);
        Assert.Equal(resultado, (await otro.SolicitudesIA.SingleAsync()).Resultado);
    }

    [Fact]
    public async Task Devuelve_el_resultado_de_la_solicitud_mas_reciente_de_la_evaluacion_y_del_tipo()
    {
        await using var db = new AppDbContext(opciones);
        var repo = Repositorio(db);
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Timeout, Base.AddHours(1)));
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Exitosa, Base));
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Error, Base.AddHours(2), tipo: TipoSalidaIA.ReporteDevolutivo));

        Assert.Equal(ResultadosSolicitudIA.Timeout, await repo.ObtenerUltimoResultadoAsync(EvaluacionId, TipoSalidaIA.InformePerfil));
        Assert.Equal(ResultadosSolicitudIA.Error, await repo.ObtenerUltimoResultadoAsync(EvaluacionId, TipoSalidaIA.ReporteDevolutivo));
        Assert.Null(await repo.ObtenerUltimoResultadoAsync(Guid.NewGuid(), TipoSalidaIA.InformePerfil));
    }

    [Fact]
    public void SolicitudIA_solo_tiene_metadatos_y_nunca_el_contenido_enviado_o_recibido()
    {
        var propiedades = typeof(SolicitudIA).GetProperties().Select(p => p.Name).Order();

        Assert.Equal(["DuracionMs", "EvaluacionId", "FechaHora", "Id", "ModeloVersion", "Resultado", "Tipo"], propiedades);
    }

    [Fact]
    public async Task Si_el_guardado_falla_no_lanza_lo_deja_en_el_log_y_no_arrastra_el_error_al_informe()
    {
        var log = new LogEnMemoria();
        var conFalla = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"solicitudes-falla-{Guid.NewGuid()}")
            .AddInterceptors(new FallaAlGuardarSolicitudIA())
            .Options;
        await using var db = new AppDbContext(conFalla);
        var solicitud = Solicitud(ResultadosSolicitudIA.RechazadaGuardarrail, Base);

        await Repositorio(db, log).RegistrarAsync(solicitud); // no lanza

        // Mismo contexto, como en un pedido real: el informe que se guarda después no arrastra la fila fallida.
        var informe = new InformeIAGuardado(EvaluacionId, new ContenidoInformeIA("Resumen FICTICIO.", [], [], [], []), [], "modelo-ficticio", 900, Base);
        await new InformeIARepositorio(db).GuardarAsync(informe);

        Assert.Equal(0, await db.SolicitudesIA.CountAsync());
        Assert.Equal(1, await db.InformesIA.CountAsync());
        var advertencia = Assert.Single(log.Entradas);
        Assert.Equal(LogLevel.Warning, advertencia.Nivel);
        Assert.Contains(solicitud.Id.ToString(), advertencia.Mensaje);
    }

    [Fact]
    public async Task Consultar_filtra_por_fecha_con_desde_inclusive_y_hasta_exclusiva_y_por_resultado()
    {
        await using var db = new AppDbContext(opciones);
        var repo = Repositorio(db);
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Exitosa, Base.AddMinutes(-1), 100)); // antes del rango
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Exitosa, Base, 200));                // borde inferior: entra
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Timeout, Base.AddMinutes(30), 300));
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Exitosa, Base.AddHours(1), 400));     // borde superior: no entra

        var rango = await repo.ConsultarAsync(new FiltroSolicitudesIA(Base, Base.AddHours(1), null), 1, 10);
        var soloTimeout = await repo.ConsultarAsync(new FiltroSolicitudesIA(null, null, ResultadosSolicitudIA.Timeout), 1, 10);

        Assert.Equal([300, 200], rango.Items.Select(s => s.DuracionMs)); // de la más reciente a la más antigua
        Assert.Equal(
            [(ResultadosSolicitudIA.Exitosa, 1, 200L), (ResultadosSolicitudIA.Timeout, 1, 300L)],
            rango.Totales.Select(t => (t.Resultado, t.Cantidad, t.DuracionTotalMs)).OrderBy(t => t.Resultado));
        Assert.Equal(ResultadosSolicitudIA.Timeout, Assert.Single(soloTimeout.Items).Resultado);
    }

    [Fact]
    public async Task Consultar_pagina_sin_cambiar_los_totales_del_filtro()
    {
        await using var db = new AppDbContext(opciones);
        var repo = Repositorio(db);
        for (var i = 0; i < 5; i++) await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Exitosa, Base.AddMinutes(i), 100 * (i + 1)));

        var segunda = await repo.ConsultarAsync(new FiltroSolicitudesIA(null, null, null), 2, 2);

        Assert.Equal([300, 200], segunda.Items.Select(s => s.DuracionMs));
        var total = Assert.Single(segunda.Totales);
        Assert.Equal((5, 1500L), (total.Cantidad, total.DuracionTotalMs));
    }

    [Fact]
    public async Task Consultar_devuelve_el_tipo_de_cada_solicitud()
    {
        await using var db = new AppDbContext(opciones);
        var repo = Repositorio(db);
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Exitosa, Base));
        await repo.RegistrarAsync(Solicitud(ResultadosSolicitudIA.Exitosa, Base.AddMinutes(1), tipo: TipoSalidaIA.ReporteDevolutivo));

        var pagina = await repo.ConsultarAsync(new FiltroSolicitudesIA(null, null, null), 1, 10);

        Assert.Equal([TipoSalidaIA.ReporteDevolutivo, TipoSalidaIA.InformePerfil], pagina.Items.Select(s => s.Tipo));
    }

    private sealed class FallaAlGuardarSolicitudIA : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<SolicitudIA>().Any(e => e.State == EntityState.Added))
                throw new DbUpdateException("Falla simulada al guardar SolicitudIA.");
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    private sealed class LogEnMemoria : ILogger<SolicitudIARepositorio>
    {
        public List<(LogLevel Nivel, string Mensaje)> Entradas { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entradas.Add((logLevel, formatter(state, exception)));
    }
}
