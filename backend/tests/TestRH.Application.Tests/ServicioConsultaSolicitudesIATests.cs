using TestRH.Application.IA;

namespace TestRH.Application.Tests;

// Datos ficticios. Consulta de SolicitudIA para el Administrador (IA-05).
public class ServicioConsultaSolicitudesIATests
{
    private static readonly DateTime Base = new(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc);
    private readonly LecturaFalsa lectura = new();
    private ServicioConsultaSolicitudesIA Servicio => new(lectura);

    [Fact]
    public async Task Sin_parametros_usa_la_primera_pagina_de_20_sin_filtros()
    {
        var r = await Servicio.ConsultarAsync(new ConsultaSolicitudesIA(null, null, null));

        Assert.Empty(r.Errores);
        Assert.Equal((1, ServicioConsultaSolicitudesIA.PageSizePorDefecto), (lectura.Pagina, lectura.TamanioPagina));
        Assert.Equal(new FiltroSolicitudesIA(null, null, null), lectura.Filtro);
        Assert.Equal((1, 20, 0), (r.Pagina!.Page, r.Pagina.PageSize, r.Pagina.Total));
    }

    [Fact]
    public async Task Pasa_las_fechas_a_UTC_y_normaliza_el_resultado()
    {
        var desde = new DateTimeOffset(2026, 11, 3, 6, 0, 0, TimeSpan.FromHours(-3));
        var hasta = new DateTimeOffset(2026, 11, 4, 0, 0, 0, TimeSpan.Zero);

        await Servicio.ConsultarAsync(new ConsultaSolicitudesIA(desde, hasta, " timeout ", 3, 50));

        Assert.Equal(new FiltroSolicitudesIA(Base, hasta.UtcDateTime, ResultadosSolicitudIA.Timeout), lectura.Filtro);
        Assert.Equal(DateTimeKind.Utc, lectura.Filtro!.Desde!.Value.Kind);
        Assert.Equal((3, 50), (lectura.Pagina, lectura.TamanioPagina));
    }

    [Fact]
    public async Task Arma_el_resumen_con_cantidad_duracion_promedio_y_tasa_de_error_sobre_todo_el_filtro()
    {
        lectura.Items = [new(Guid.NewGuid(), Guid.NewGuid(), TipoSalidaIA.ReporteDevolutivo, Base, ResultadosSolicitudIA.Exitosa, "modelo-ficticio", 1000)];
        lectura.Totales =
        [
            new(ResultadosSolicitudIA.Exitosa, 3, 3000),
            new(ResultadosSolicitudIA.Timeout, 1, 30000),
            new(ResultadosSolicitudIA.Error, 2, 1001),
        ];

        var pagina = (await Servicio.ConsultarAsync(new ConsultaSolicitudesIA(null, null, null, 1, 1))).Pagina!;

        var item = Assert.Single(pagina.Items);
        Assert.Equal(("ReporteDevolutivo", ResultadosSolicitudIA.Exitosa, "modelo-ficticio", 1000), (item.Tipo, item.Resultado, item.ModeloVersion, item.DuracionMs));
        Assert.Equal(6, pagina.Total);
        Assert.Equal(6, pagina.Resumen.Cantidad);
        Assert.Equal(5667, pagina.Resumen.DuracionPromedioMs); // 34001 / 6 = 5666,8
        Assert.Equal(0.5m, pagina.Resumen.TasaError);           // 3 de 6 no fueron exitosas
        Assert.Equal(ResultadosSolicitudIA.Todos, pagina.Resumen.PorResultado.Keys);
        Assert.Equal((3, 2, 1, 0), (
            pagina.Resumen.PorResultado[ResultadosSolicitudIA.Exitosa],
            pagina.Resumen.PorResultado[ResultadosSolicitudIA.Error],
            pagina.Resumen.PorResultado[ResultadosSolicitudIA.Timeout],
            pagina.Resumen.PorResultado[ResultadosSolicitudIA.ProveedorNoDisponible]));
    }

    [Fact]
    public async Task La_tasa_de_error_se_redondea_a_cuatro_decimales()
    {
        lectura.Totales = [new(ResultadosSolicitudIA.Exitosa, 2, 0), new(ResultadosSolicitudIA.ProveedorNoDisponible, 1, 0)];

        var resumen = (await Servicio.ConsultarAsync(new ConsultaSolicitudesIA(null, null, null))).Pagina!.Resumen;

        Assert.Equal(0.3333m, resumen.TasaError);
    }

    [Fact]
    public async Task Sin_solicitudes_el_resumen_queda_en_cero()
    {
        var resumen = (await Servicio.ConsultarAsync(new ConsultaSolicitudesIA(null, null, null))).Pagina!.Resumen;

        Assert.Equal((0, 0, 0m), (resumen.Cantidad, resumen.DuracionPromedioMs, resumen.TasaError));
        Assert.All(resumen.PorResultado.Values, v => Assert.Equal(0, v));
    }

    public static TheoryData<ConsultaSolicitudesIA, string> Invalidas => new()
    {
        { new(null, null, null, Page: 0), "page" },
        { new(null, null, null, PageSize: 0), "pageSize" },
        { new(null, null, null, PageSize: ServicioConsultaSolicitudesIA.PageSizeMaximo + 1), "pageSize" },
        { new(null, null, null, Page: int.MaxValue, PageSize: 100), "page" },
        { new(new DateTimeOffset(Base.AddDays(1)), new DateTimeOffset(Base), null), "desde" },
        { new(null, null, "Rechazada"), "resultado" },
    };

    [Theory]
    [MemberData(nameof(Invalidas))]
    public async Task Parametros_invalidos_devuelven_errores_sin_consultar(ConsultaSolicitudesIA consulta, string campo)
    {
        var r = await Servicio.ConsultarAsync(consulta);

        Assert.Null(r.Pagina);
        Assert.StartsWith(campo + " ", Assert.Single(r.Errores));
        Assert.Null(lectura.Filtro);
    }

    [Fact]
    public void La_respuesta_solo_expone_metadatos()
    {
        var propiedades = typeof(SolicitudIADto).GetProperties().Select(p => p.Name).Order();

        Assert.Equal(["DuracionMs", "EvaluacionId", "FechaHora", "Id", "ModeloVersion", "Resultado", "Tipo"], propiedades);
    }

    private sealed class LecturaFalsa : ISolicitudesIALectura
    {
        public FiltroSolicitudesIA? Filtro { get; private set; }
        public int Pagina { get; private set; }
        public int TamanioPagina { get; private set; }
        public IReadOnlyList<SolicitudIARegistro> Items { get; set; } = [];
        public IReadOnlyList<TotalResultadoSolicitudIA> Totales { get; set; } = [];

        public Task<PaginaSolicitudesIA> ConsultarAsync(FiltroSolicitudesIA filtro, int pagina, int tamanioPagina, CancellationToken ct = default)
        {
            (Filtro, Pagina, TamanioPagina) = (filtro, pagina, tamanioPagina);
            return Task.FromResult(new PaginaSolicitudesIA(Items, Totales));
        }
    }
}
