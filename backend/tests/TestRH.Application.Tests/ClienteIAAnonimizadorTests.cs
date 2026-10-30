using System.Text.Json;
using TestRH.Application.Auditoria;
using TestRH.Application.IA;

namespace TestRH.Application.Tests;

// Datos ficticios.
public class ClienteIAAnonimizadorTests
{
    private readonly ClienteIAEspia proveedor = new();
    private readonly AuditoriaFalsa auditoria = new();
    private readonly ClienteIAAnonimizador decorador;

    public ClienteIAAnonimizadorTests() => decorador = new ClienteIAAnonimizador(proveedor, auditoria);

    private static DimensionAnonimaIA Dimension(
        string codigo = "D1",
        string nombre = "Estabilidad Emocional",
        string? descriptor = "Medio Alto",
        decimal? minimo = 40,
        decimal? maximo = 80,
        string? estado = "Coincide") =>
        new(codigo, nombre, 55, 70, descriptor, minimo, maximo, estado);

    private static SolicitudAnonimaIA Informe(
        string instrucciones = "Describí cada dimensión con hasta 5 oraciones y sugerí 3 preguntas de entrevista.",
        DimensionAnonimaIA? dimension = null) =>
        new(TipoSalidaIA.InformePerfil, instrucciones, [dimension ?? Dimension()], [new MarcaValidezIA("Latencia", false)]);

    private static SolicitudAnonimaIA Reporte(DimensionAnonimaIA dimension, IReadOnlyList<MarcaValidezIA>? marcas = null) =>
        new(TipoSalidaIA.ReporteDevolutivo, "Describí fortalezas y estilo de trabajo.", [dimension], marcas ?? []);

    [Fact]
    public async Task Solicitud_limpia_se_delega_al_proveedor_y_la_respuesta_vuelve_sin_cambios()
    {
        var solicitud = Informe();

        var respuesta = await decorador.GenerarAsync(solicitud);

        Assert.Same(solicitud, Assert.Single(proveedor.Recibidas));
        Assert.Same(proveedor.Respuesta, respuesta);
        Assert.Empty(auditoria.Registros);
    }

    [Fact]
    public async Task Reporte_sin_rango_ni_estado_ni_marcas_se_delega()
    {
        await decorador.GenerarAsync(Reporte(Dimension(minimo: null, maximo: null, estado: null)));

        Assert.Single(proveedor.Recibidas);
    }

    public static TheoryData<SolicitudAnonimaIA, string> SolicitudesConDatosPersonales => new()
    {
        { Informe(dimension: Dimension(descriptor: "Contacto ficticia.prueba@example.com")), "ficticia.prueba@example.com" },
        { Informe("Avisar al +54 9 11 5555-0000 al terminar."), "5555-0000" },
        { Informe(dimension: Dimension(descriptor: "DNI 30.123.456")), "30.123.456" },
        { Informe(dimension: Dimension(codigo: "30123456")), "30123456" },
        { Informe("Informe para Juana Ficticia Pérez."), "Juana Ficticia Pérez" },
        { Informe(dimension: Dimension(estado: "coincide@example.com")), "coincide@example.com" },
    };

    [Theory]
    [MemberData(nameof(SolicitudesConDatosPersonales))]
    public async Task Con_un_dato_personal_falla_cerrado_y_nunca_llama_al_proveedor(SolicitudAnonimaIA solicitud, string dato)
    {
        var error = await Assert.ThrowsAsync<EnvioIABloqueadoException>(() => decorador.GenerarAsync(solicitud));

        Assert.Empty(proveedor.Recibidas);
        Assert.DoesNotContain(dato, error.Message);
        var registro = Assert.Single(auditoria.Registros);
        Assert.Equal(("EnvioIABloqueado", "SolicitudIA", error.IntentoId), (registro.Accion, registro.Entidad, registro.EntidadId));
        Assert.DoesNotContain(dato, registro.Detalle);
    }

    [Fact]
    public async Task Mayusculas_en_nombre_y_descriptor_de_dimension_no_se_toman_como_nombre_propio()
    {
        await decorador.GenerarAsync(Informe(dimension: Dimension(nombre: "Tolerancia Bajo Presión", descriptor: "Muy Alto")));

        Assert.Single(proveedor.Recibidas);
    }

    public static TheoryData<SolicitudAnonimaIA> ReportesConDatosDelPuesto => new()
    {
        Reporte(Dimension(maximo: null, estado: null)),
        Reporte(Dimension(minimo: null, estado: null)),
        Reporte(Dimension(minimo: null, maximo: null)),
        Reporte(Dimension(minimo: null, maximo: null, estado: null), [new MarcaValidezIA("Latencia", true)]),
    };

    [Theory]
    [MemberData(nameof(ReportesConDatosDelPuesto))]
    public async Task Reporte_devolutivo_con_datos_del_puesto_o_de_validez_falla_cerrado(SolicitudAnonimaIA solicitud)
    {
        var error = await Assert.ThrowsAsync<EnvioIABloqueadoException>(() => decorador.GenerarAsync(solicitud));

        Assert.Empty(proveedor.Recibidas);
        Assert.Equal(error.IntentoId, Assert.Single(auditoria.Registros).EntidadId);
    }

    [Fact]
    public void La_solicitud_serializada_solo_contiene_claves_de_la_lista_blanca()
    {
        string[] listaBlanca =
        [
            "Tipo", "Instrucciones", "Dimensiones", "MarcasValidez", "Codigo", "Nombre", "ValorBruto", "Percentil",
            "Descriptor", "RequeridoMinimo", "RequeridoMaximo", "Estado", "Detector", "Superado",
        ];
        string[] identidad = ["Apellido", "Documento", "NumeroDocumento", "Email", "Correo", "Telefono", "Puesto", "Empresa"];

        var claves = Claves(JsonSerializer.SerializeToElement(Informe())).ToHashSet();

        Assert.Subset(listaBlanca.ToHashSet(), claves);
        Assert.Empty(claves.Intersect(identidad));
    }

    private static IEnumerable<string> Claves(JsonElement elemento) => elemento.ValueKind switch
    {
        JsonValueKind.Object => elemento.EnumerateObject().SelectMany(p => Claves(p.Value).Prepend(p.Name)),
        JsonValueKind.Array => elemento.EnumerateArray().SelectMany(Claves),
        _ => [],
    };

    private sealed class ClienteIAEspia : IClienteIA
    {
        public List<SolicitudAnonimaIA> Recibidas { get; } = [];
        public RespuestaClienteIA Respuesta { get; } = new("{\"resumen\":\"FICTICIO\"}", "modelo-ficticio");

        public Task<RespuestaClienteIA> GenerarAsync(SolicitudAnonimaIA solicitud, CancellationToken ct = default)
        {
            Recibidas.Add(solicitud);
            return Task.FromResult(Respuesta);
        }
    }

    private sealed class AuditoriaFalsa : IAuditoriaRegistro
    {
        public List<(string Accion, string Entidad, Guid EntidadId, string Detalle)> Registros { get; } = [];

        public Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default)
        {
            Registros.Add((accion, entidad, entidadId, detalle));
            return Task.CompletedTask;
        }
    }
}
