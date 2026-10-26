namespace TestRH.Domain.Psicometria;

public static class TiposCorreccion
{
    public const string SumaSimple = "SUMA_SIMPLE";
    public const string SumaPonderada = "SUMA_PONDERADA";
    public const string PromedioDimension = "PROMEDIO_DIMENSION";

    public static readonly IReadOnlyList<string> Todos = [SumaSimple, SumaPonderada, PromedioDimension];

    public static string Normalizar(string? tipo) =>
        (tipo?.Trim().Replace("-", "_").Replace(" ", "_").ToUpperInvariant()) switch
        {
            "SUMASIMPLE" or "SUMA_SIMPLE" => SumaSimple,
            "SUMAPONDERADA" or "SUMA_PONDERADA" => SumaPonderada,
            "PROMEDIODIMENSION" or "PROMEDIO_DIMENSION" or "PROMEDIO_POR_DIMENSION" => PromedioDimension,
            var otro => otro ?? string.Empty
        };

    public static bool EsValido(string? tipo) =>
        !string.IsNullOrWhiteSpace(tipo) &&
        Todos.Contains(Normalizar(tipo), StringComparer.Ordinal);
}

public sealed record RespuestaEntrada(Guid ItemId, Guid? OpcionRespuestaId);

public sealed record ResultadoCorreccion(
    Guid InstrumentoId,
    IReadOnlyList<Puntaje> Puntajes,
    IReadOnlyDictionary<Guid, string?> DescriptoresPorDimension);

public interface ICorrectorStrategy
{
    string TipoCorreccion { get; }
    ResultadoCorreccion Corregir(
        Guid evaluacionId,
        Instrumento instrumento,
        IReadOnlyCollection<RespuestaEntrada> respuestas,
        DateTime fechaCalculo);
}

public interface ICorrectorFactory
{
    ICorrectorStrategy Resolver(string tipoCorreccion);
}

/// <summary>
/// Template Method del motor determinístico de corrección psicométrica (RF-05, RNF-06, EVA-02).
/// Fija el esqueleto: validar -> puntuar ítems -> agregar por dimensión -> aplicar baremo -> calcular total.
/// Sin acceso a base de datos, reloj del sistema ni servicios externos.
/// </summary>
public abstract class CorrectorInstrumentoBase : ICorrectorStrategy
{
    public abstract string TipoCorreccion { get; }

    public ResultadoCorreccion Corregir(
        Guid evaluacionId,
        Instrumento instrumento,
        IReadOnlyCollection<RespuestaEntrada> respuestas,
        DateTime fechaCalculo)
    {
        ArgumentNullException.ThrowIfNull(instrumento);
        ArgumentNullException.ThrowIfNull(respuestas);

        ValidarInstrumentoYRespuestas(instrumento, respuestas);

        var mapaRespuestas = respuestas.ToDictionary(r => r.ItemId, r => r.OpcionRespuestaId);
        var puntajes = new List<Puntaje>();
        var descriptores = new Dictionary<Guid, string?>();

        // 1. Puntuar cada ítem (valor bruto base de la opción elegida).
        var opcionesElegidas = new Dictionary<Guid, OpcionRespuesta>();
        foreach (var item in instrumento.Items.OrderBy(i => i.Orden))
        {
            var opcionId = mapaRespuestas[item.Id]!.Value;
            var opcion = item.Opciones.Single(o => o.Id == opcionId);
            opcionesElegidas[item.Id] = opcion;

            var valorItem = Math.Round(opcion.Valor, 2, MidpointRounding.AwayFromZero);
            puntajes.Add(Puntaje.DeItem(evaluacionId, instrumento.Id, item.Id, valorItem, fechaCalculo));
        }

        // 2. Agregar por dimensión usando la estrategia específica y aplicar baremo.
        var totalesDimension = new List<decimal>();
        foreach (var dimension in instrumento.Dimensiones.OrderBy(d => d.Codigo, StringComparer.Ordinal))
        {
            var aportes = ObtenerAportesDimension(instrumento, dimension.Id, opcionesElegidas);
            var brutoDimension = Math.Round(CalcularValorDimension(aportes), 2, MidpointRounding.AwayFromZero);
            var (percentil, descriptor) = AplicarBaremo(dimension, brutoDimension);

            totalesDimension.Add(brutoDimension);
            descriptores[dimension.Id] = descriptor;
            puntajes.Add(Puntaje.DeDimension(evaluacionId, instrumento.Id, dimension.Id, brutoDimension, percentil, fechaCalculo));
        }

        // 3. Calcular puntaje total del instrumento.
        var valorTotal = totalesDimension.Count > 0
            ? Math.Round(totalesDimension.Sum(), 2, MidpointRounding.AwayFromZero)
            : Math.Round(opcionesElegidas.Values.Sum(o => o.Valor), 2, MidpointRounding.AwayFromZero);

        puntajes.Add(Puntaje.Total(evaluacionId, instrumento.Id, valorTotal, fechaCalculo));

        return new ResultadoCorreccion(instrumento.Id, puntajes, descriptores);
    }

    protected abstract decimal CalcularValorDimension(IReadOnlyList<(decimal ValorItem, decimal Peso)> aportes);

    protected static decimal PuntuarItemConClave(Item item, OpcionRespuesta elegida, bool invertido)
    {
        if (!invertido) return elegida.Valor;
        var min = item.Opciones.Min(o => o.Valor);
        var max = item.Opciones.Max(o => o.Valor);
        return (max + min) - elegida.Valor;
    }

    private static List<(decimal ValorItem, decimal Peso)> ObtenerAportesDimension(
        Instrumento instrumento,
        Guid dimensionId,
        IReadOnlyDictionary<Guid, OpcionRespuesta> opcionesElegidas)
    {
        var aportes = new List<(decimal ValorItem, decimal Peso)>();
        foreach (var item in instrumento.Items.OrderBy(i => i.Orden))
        {
            foreach (var clave in item.Claves.Where(c => c.DimensionId == dimensionId))
            {
                var valor = PuntuarItemConClave(item, opcionesElegidas[item.Id], clave.Invertido);
                aportes.Add((valor, clave.Peso));
            }
        }
        return aportes;
    }

    private static (decimal? Percentil, string? Descriptor) AplicarBaremo(Dimension dimension, decimal valorBruto)
    {
        if (dimension.Baremos.Count == 0) return (null, null);

        Dimension.ValidarTramosBaremo(dimension.Baremos);

        var coincidencias = dimension.Baremos
            .Where(b => valorBruto >= b.PuntajeDesde && valorBruto <= b.PuntajeHasta)
            .ToList();

        if (coincidencias.Count == 0)
            throw new InvalidOperationException(
                $"El puntaje {valorBruto} de la dimensión '{dimension.Codigo}' no está cubierto por ningún tramo del baremo.");

        if (coincidencias.Count > 1)
            throw new InvalidOperationException(
                $"El puntaje {valorBruto} de la dimensión '{dimension.Codigo}' coincide con múltiples tramos solapados del baremo.");

        var tramo = coincidencias[0];
        return (Math.Round(tramo.Percentil, 2, MidpointRounding.AwayFromZero), tramo.Descriptor);
    }

    private static void ValidarInstrumentoYRespuestas(
        Instrumento instrumento,
        IReadOnlyCollection<RespuestaEntrada> respuestas)
    {
        if (instrumento.Items.Count == 0)
            throw new InvalidOperationException($"El instrumento '{instrumento.Codigo}' no tiene ítems configurados.");

        var porItem = new Dictionary<Guid, Guid?>();
        foreach (var r in respuestas)
        {
            porItem[r.ItemId] = r.OpcionRespuestaId;
        }

        foreach (var item in instrumento.Items.OrderBy(i => i.Orden))
        {
            if (item.Opciones.Count == 0)
                throw new InvalidOperationException($"El ítem {item.Orden} del instrumento '{instrumento.Codigo}' no tiene opciones.");

            if (!porItem.TryGetValue(item.Id, out var opcionId) || opcionId is null || opcionId == Guid.Empty)
                throw new InvalidOperationException($"Falta responder el ítem {item.Orden} del instrumento '{instrumento.Nombre}'.");

            if (item.Opciones.All(o => o.Id != opcionId.Value))
                throw new InvalidOperationException($"La opción seleccionada para el ítem {item.Orden} no pertenece al ítem.");
        }
    }
}

/// <summary>Strategy 1: Suma directa de ítems (con inversión si la clave lo indica).</summary>
public sealed class CorrectorSumaSimpleStrategy : CorrectorInstrumentoBase
{
    public override string TipoCorreccion => TiposCorreccion.SumaSimple;

    protected override decimal CalcularValorDimension(IReadOnlyList<(decimal ValorItem, decimal Peso)> aportes) =>
        aportes.Sum(a => a.ValorItem);
}

/// <summary>Strategy 2: Suma ponderada por el peso de cada clave de corrección.</summary>
public sealed class CorrectorSumaPonderadaStrategy : CorrectorInstrumentoBase
{
    public override string TipoCorreccion => TiposCorreccion.SumaPonderada;

    protected override decimal CalcularValorDimension(IReadOnlyList<(decimal ValorItem, decimal Peso)> aportes) =>
        aportes.Sum(a => a.ValorItem * a.Peso);
}

/// <summary>Strategy 3: Promedio ponderado por dimensión.</summary>
public sealed class CorrectorPromedioDimensionStrategy : CorrectorInstrumentoBase
{
    public override string TipoCorreccion => TiposCorreccion.PromedioDimension;

    protected override decimal CalcularValorDimension(IReadOnlyList<(decimal ValorItem, decimal Peso)> aportes)
    {
        var sumaPesos = aportes.Sum(a => a.Peso);
        return sumaPesos <= 0m ? 0m : aportes.Sum(a => a.ValorItem * a.Peso) / sumaPesos;
    }
}

/// <summary>Factory Method que resuelve la Strategy según Instrumento.TipoCorreccion (ADR 0003).</summary>
public sealed class CorrectorFactory : ICorrectorFactory
{
    private readonly IReadOnlyDictionary<string, ICorrectorStrategy> estrategias;

    public CorrectorFactory(IEnumerable<ICorrectorStrategy> estrategiasRegistradas)
    {
        estrategias = estrategiasRegistradas.ToDictionary(
            e => e.TipoCorreccion.Trim().ToUpperInvariant(),
            e => e,
            StringComparer.Ordinal);
    }

    public static CorrectorFactory PorDefecto() => new([
        new CorrectorSumaSimpleStrategy(),
        new CorrectorSumaPonderadaStrategy(),
        new CorrectorPromedioDimensionStrategy(),
    ]);

    public ICorrectorStrategy Resolver(string tipoCorreccion)
    {
        if (!string.IsNullOrWhiteSpace(tipoCorreccion) &&
            estrategias.TryGetValue(TiposCorreccion.Normalizar(tipoCorreccion), out var estrategia))
        {
            return estrategia;
        }

        throw new InvalidOperationException($"El tipo de corrección '{tipoCorreccion}' no está registrado en el motor.");
    }
}
