using TestRH.Domain.Psicometria;

namespace TestRH.Application.Tests;

// Datos ficticios.
public class MotorCorreccionTests
{
    private static readonly DateTime FechaFija = new(2026, 10, 21, 12, 0, 0, DateTimeKind.Utc);
    private readonly CorrectorFactory factory = CorrectorFactory.PorDefecto();

    private static (Instrumento Inst, Guid DimId, Item Pregunta1, Item Pregunta2) ConstruirInstrumentoPrueba(
        string tipoCorreccion,
        decimal peso1 = 1m,
        decimal peso2 = 1m,
        bool invertido2 = false)
    {
        var inst = Instrumento.Crear("TEST-FICT", "Instrumento Ficticio", 1, tipoCorreccion);
        var dim = inst.AgregarDimension("DIM1", "Dimensión Ficticia");
        dim.AgregarBaremo(0m, 4m, 25m, "Bajo");
        dim.AgregarBaremo(4.01m, 7m, 60m, "Medio");
        dim.AgregarBaremo(7.01m, 20m, 95m, "Alto");

        var item1 = inst.AgregarItem(1, "Enunciado ficticio 1");
        item1.AgregarOpcion(1, "Nunca", 1m);
        item1.AgregarOpcion(2, "A veces", 2m);
        item1.AgregarOpcion(3, "Siempre", 4m);
        item1.AgregarClave(dim.Id, peso1, invertido: false);

        var item2 = inst.AgregarItem(2, "Enunciado ficticio 2");
        item2.AgregarOpcion(1, "Nunca", 1m);
        item2.AgregarOpcion(2, "A veces", 2m);
        item2.AgregarOpcion(3, "Siempre", 4m);
        item2.AgregarClave(dim.Id, peso2, invertido: invertido2);

        return (inst, dim.Id, item1, item2);
    }

    [Fact]
    public void SumaSimple_con_item_invertido_calcula_bruto_percentil_y_total()
    {
        // Item 1 (directo): elige valor 4 -> aporta 4
        // Item 2 (invertido en escala 1..4): elige valor 1 -> aporta (4 + 1) - 1 = 4
        // Total dimensión = 8 -> tramo [7.01..20] -> percentil 95 ("Alto")
        var (inst, dimId, item1, item2) = ConstruirInstrumentoPrueba(TiposCorreccion.SumaSimple, invertido2: true);
        var respuestas = new[]
        {
            new RespuestaEntrada(item1.Id, item1.Opciones[2].Id), // valor 4
            new RespuestaEntrada(item2.Id, item2.Opciones[0].Id), // valor 1 (invertido = 4)
        };

        var resultado = factory.Resolver(inst.TipoCorreccion).Corregir(Guid.NewGuid(), inst, respuestas, FechaFija);

        var puntajeDim = Assert.Single(resultado.Puntajes, p => p.Nivel == NivelesPuntaje.Dimension);
        Assert.Equal(dimId, puntajeDim.DimensionId);
        Assert.Equal(8m, puntajeDim.ValorBruto);
        Assert.Equal(95m, puntajeDim.Percentil);
        Assert.Equal("Alto", resultado.DescriptoresPorDimension[dimId]);

        var total = Assert.Single(resultado.Puntajes, p => p.Nivel == NivelesPuntaje.Total);
        Assert.Equal(8m, total.ValorBruto);
    }

    [Fact]
    public void SumaPonderada_multiplica_por_el_peso_de_la_clave()
    {
        // Item 1: valor 2 * peso 1.5 = 3.0
        // Item 2: valor 2 * peso 2.0 = 4.0
        // Total dimensión = 7.0 -> borde exacto de tramo [4.01..7] -> percentil 60 ("Medio")
        var (inst, dimId, item1, item2) = ConstruirInstrumentoPrueba(TiposCorreccion.SumaPonderada, peso1: 1.5m, peso2: 2.0m);
        var respuestas = new[]
        {
            new RespuestaEntrada(item1.Id, item1.Opciones[1].Id), // valor 2
            new RespuestaEntrada(item2.Id, item2.Opciones[1].Id), // valor 2
        };

        var resultado = factory.Resolver(inst.TipoCorreccion).Corregir(Guid.NewGuid(), inst, respuestas, FechaFija);

        var puntajeDim = Assert.Single(resultado.Puntajes, p => p.Nivel == NivelesPuntaje.Dimension);
        Assert.Equal(dimId, puntajeDim.DimensionId);
        Assert.Equal(7.0m, puntajeDim.ValorBruto);
        Assert.Equal(60m, puntajeDim.Percentil);
    }

    [Fact]
    public void PromedioDimension_calcula_promedio_ponderado()
    {
        // Item 1: valor 4 * peso 1 = 4
        // Item 2: valor 2 * peso 3 = 6
        // Suma pesos = 4 -> promedio = 10 / 4 = 2.5 -> tramo [0..4] -> percentil 25
        var (inst, _, item1, item2) = ConstruirInstrumentoPrueba(TiposCorreccion.PromedioDimension, peso1: 1m, peso2: 3m);
        var respuestas = new[]
        {
            new RespuestaEntrada(item1.Id, item1.Opciones[2].Id), // valor 4
            new RespuestaEntrada(item2.Id, item2.Opciones[1].Id), // valor 2
        };

        var resultado = factory.Resolver(inst.TipoCorreccion).Corregir(Guid.NewGuid(), inst, respuestas, FechaFija);

        var puntajeDim = Assert.Single(resultado.Puntajes, p => p.Nivel == NivelesPuntaje.Dimension);
        Assert.Equal(2.5m, puntajeDim.ValorBruto);
        Assert.Equal(25m, puntajeDim.Percentil);
    }

    [Fact]
    public void Evaluacion_con_item_sin_responder_lanza_excepcion_clara()
    {
        var (inst, _, item1, _) = ConstruirInstrumentoPrueba(TiposCorreccion.SumaSimple);
        var respuestas = new[] { new RespuestaEntrada(item1.Id, item1.Opciones[0].Id) };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            factory.Resolver(inst.TipoCorreccion).Corregir(Guid.NewGuid(), inst, respuestas, FechaFija));

        Assert.Contains("Falta responder el ítem 2", ex.Message);
    }

    [Fact]
    public void Tipo_de_correccion_desconocido_lanza_excepcion()
    {
        Assert.Throws<InvalidOperationException>(() => factory.Resolver("ALGORITMO_INEXISTENTE"));
    }

    [Fact]
    public void Baremo_con_hueco_no_lanza_excepcion_y_nunca_inventa_percentil()
    {
        var inst = Instrumento.Crear("HUECO", "Prueba Hueco", 1, TiposCorreccion.SumaSimple);
        var dim = inst.AgregarDimension("D1", "Dimensión");
        dim.AgregarBaremo(1m, 2m, 20m, "Bajo");
        dim.AgregarBaremo(5m, 8m, 80m, "Alto"); // hueco en 3..4

        var item = inst.AgregarItem(1, "Pregunta");
        var op = item.AgregarOpcion(1, "Tres", 3m);
        item.AgregarOpcion(2, "Cuatro", 4m);
        item.AgregarClave(dim.Id, 1m, false);

        var resultado = factory.Resolver(TiposCorreccion.SumaSimple)
            .Corregir(Guid.NewGuid(), inst, [new RespuestaEntrada(item.Id, op.Id)], FechaFija);

        var puntajeDim = Assert.Single(resultado.Puntajes, p => p.Nivel == NivelesPuntaje.Dimension);
        Assert.Equal(3m, puntajeDim.ValorBruto);
        Assert.Null(puntajeDim.Percentil);
        Assert.Null(resultado.DescriptoresPorDimension[dim.Id]);
    }

    // ---------- (a) Valor sin tramo de baremo: percentil nulo, sin excepción ----------

    // Baremo FICTICIO [2..3] y [4..6]: deja el hueco (3..4) de 1 punto que hoy admite InstrumentoService.
    private static (Instrumento Inst, Guid DimId, RespuestaEntrada[] Respuestas) InstrumentoFicticioDosItems(
        string tipoCorreccion,
        decimal valor1,
        decimal peso1,
        decimal valor2,
        decimal peso2)
    {
        var inst = Instrumento.Crear("BAREMO-FICT", "Instrumento Ficticio de Baremo", 1, tipoCorreccion);
        var dim = inst.AgregarDimension("DIM1", "Dimensión Ficticia");
        dim.AgregarBaremo(2m, 3m, 25m, "Bajo");
        dim.AgregarBaremo(4m, 6m, 80m, "Alto");

        var item1 = inst.AgregarItem(1, "Enunciado ficticio 1");
        var op1 = item1.AgregarOpcion(1, "Opción ficticia", valor1);
        item1.AgregarClave(dim.Id, peso1);

        var item2 = inst.AgregarItem(2, "Enunciado ficticio 2");
        var op2 = item2.AgregarOpcion(1, "Opción ficticia", valor2);
        item2.AgregarClave(dim.Id, peso2);

        return (inst, dim.Id, [new RespuestaEntrada(item1.Id, op1.Id), new RespuestaEntrada(item2.Id, op2.Id)]);
    }

    // tipo, valor1, peso1, valor2, peso2, bruto esperado de la dimensión.
    public static TheoryData<string, decimal, decimal, decimal, decimal, decimal> ValoresSinTramo => new()
    {
        { TiposCorreccion.SumaSimple, 2m, 1m, 1.5m, 1m, 3.5m },        // 2 + 1.5 = 3.5 (hueco)
        { TiposCorreccion.SumaPonderada, 1m, 1.5m, 1m, 2m, 3.5m },     // 1*1.5 + 1*2 = 3.5 (hueco)
        { TiposCorreccion.PromedioDimension, 3m, 1m, 4m, 1m, 3.5m },   // (3 + 4) / 2 = 3.5 (hueco)
        { TiposCorreccion.SumaSimple, 0.5m, 1m, 0.5m, 1m, 1m },        // debajo del primer tramo
        { TiposCorreccion.SumaSimple, 3.5m, 1m, 3.5m, 1m, 7m },        // arriba del último tramo
    };

    [Theory]
    [MemberData(nameof(ValoresSinTramo))]
    public void Valor_sin_tramo_de_baremo_da_percentil_y_descriptor_nulos_sin_excepcion(
        string tipo, decimal valor1, decimal peso1, decimal valor2, decimal peso2, decimal brutoEsperado)
    {
        var (inst, dimId, respuestas) = InstrumentoFicticioDosItems(tipo, valor1, peso1, valor2, peso2);

        var resultado = factory.Resolver(inst.TipoCorreccion).Corregir(Guid.NewGuid(), inst, respuestas, FechaFija);

        var puntajeDim = Assert.Single(resultado.Puntajes, p => p.Nivel == NivelesPuntaje.Dimension);
        Assert.Equal(brutoEsperado, puntajeDim.ValorBruto);
        Assert.Null(puntajeDim.Percentil);
        Assert.Null(resultado.DescriptoresPorDimension[dimId]);

        var total = Assert.Single(resultado.Puntajes, p => p.Nivel == NivelesPuntaje.Total);
        Assert.Equal(brutoEsperado, total.ValorBruto);
    }

    [Fact]
    public void Determinismo_mil_ejecuciones_producen_exactamente_el_mismo_resultado()
    {
        var (inst, dimId, item1, item2) = ConstruirInstrumentoPrueba(TiposCorreccion.SumaPonderada, 1.25m, 0.75m, invertido2: true);
        var respuestas = new[]
        {
            new RespuestaEntrada(item1.Id, item1.Opciones[2].Id),
            new RespuestaEntrada(item2.Id, item2.Opciones[1].Id),
        };
        var corrector = factory.Resolver(inst.TipoCorreccion);
        var evaluacionId = Guid.NewGuid();

        var baseRes = corrector.Corregir(evaluacionId, inst, respuestas, FechaFija);
        var esperadoDim = baseRes.Puntajes.Single(p => p.Nivel == NivelesPuntaje.Dimension);

        for (var i = 0; i < 1000; i++)
        {
            var actual = corrector.Corregir(evaluacionId, inst, respuestas, FechaFija);
            var dimActual = actual.Puntajes.Single(p => p.Nivel == NivelesPuntaje.Dimension);
            Assert.Equal(esperadoDim.ValorBruto, dimActual.ValorBruto);
            Assert.Equal(esperadoDim.Percentil, dimActual.Percentil);
            Assert.Equal(baseRes.DescriptoresPorDimension[dimId], actual.DescriptoresPorDimension[dimId]);
        }
    }

    [Fact]
    public void Patron_State_respeta_la_matriz_de_transiciones_validas_e_invalidas()
    {
        var instId = Guid.NewGuid();
        var itemId = Guid.NewGuid();
        var opId = Guid.NewGuid();
        var ev = Evaluacion.Asignar(Guid.NewGuid(), Guid.NewGuid(), [(instId, 1)], FechaFija);

        Assert.Equal(EstadosEvaluacion.Asignada, ev.Estado);

        // En Asignada no se puede responder, enviar ni corregir.
        Assert.Throws<TransicionEstadoInvalidaException>(() => ev.RegistrarRespuesta(itemId, opId, 500, FechaFija));
        Assert.Throws<TransicionEstadoInvalidaException>(() => ev.MarcarCompletada(FechaFija));
        Assert.Throws<TransicionEstadoInvalidaException>(() => ev.RegistrarCorreccion([], FechaFija));

        // Iniciar pasa a EnCurso y admite respuestas y envío.
        ev.Iniciar(FechaFija);
        Assert.Equal(EstadosEvaluacion.EnCurso, ev.Estado);

        ev.RegistrarRespuesta(itemId, opId, 800, FechaFija);
        Assert.Single(ev.Respuestas);

        // EnCurso no admite Corregir sin pasar antes por Completada.
        Assert.Throws<TransicionEstadoInvalidaException>(() => ev.RegistrarCorreccion([], FechaFija));

        // Enviar pasa a Completada; ya no admite más respuestas.
        ev.MarcarCompletada(FechaFija);
        Assert.Equal(EstadosEvaluacion.Completada, ev.Estado);
        Assert.Throws<TransicionEstadoInvalidaException>(() => ev.RegistrarRespuesta(itemId, opId, 900, FechaFija));

        // Corregir pasa a Corregida (estado final).
        ev.RegistrarCorreccion([Puntaje.Total(ev.Id, instId, 4m, FechaFija)], FechaFija);
        Assert.Equal(EstadosEvaluacion.Corregida, ev.Estado);
        Assert.Throws<TransicionEstadoInvalidaException>(() => ev.Iniciar(FechaFija));
        Assert.Throws<TransicionEstadoInvalidaException>(() => ev.RegistrarRespuesta(itemId, opId, 900, FechaFija));
        Assert.Throws<TransicionEstadoInvalidaException>(() => ev.MarcarCompletada(FechaFija));
    }
}
