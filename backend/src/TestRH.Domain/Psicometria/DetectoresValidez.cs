using System.Globalization;

namespace TestRH.Domain.Psicometria;

// Detección de sesgo y escalas de validez (RF-07, RNF-06 Chain of Responsibility, ADR 0006).
// Lógica pura: sin EF Core, HTTP ni IA. Los umbrales son datos del instrumento (UmbralValidez), nunca constantes.
// Un detector solo marca el protocolo para revisión profesional: nunca lo invalida, descarta ni emite un veredicto.

/// <summary>Códigos de los detectores, en mayúsculas como los de <see cref="TiposCorreccion"/>.</summary>
public static class CodigosDetectorValidez
{
    public const string DeseabilidadSocial = "DESEABILIDAD_SOCIAL";
    public const string Latencia = "LATENCIA";
    public const string PatronMecanico = "PATRON_MECANICO";
    public const string ConsistenciaInterna = "CONSISTENCIA_INTERNA";
}

/// <summary>Valores de <see cref="UmbralValidez.Tipo"/> que leen los detectores (provisorios, ADR 0006).</summary>
public static class TiposUmbralValidez
{
    /// <summary>Máximo del promedio normalizado en ítems de deseabilidad social (0 a 1).</summary>
    public const string DeseabilidadSocial = "DESEABILIDAD_SOCIAL";

    /// <summary>Latencia mínima esperable por ítem, en milisegundos.</summary>
    public const string LatenciaMinMs = "LATENCIA_MIN_MS";

    /// <summary>Máxima proporción de ítems respondidos por debajo de <see cref="LatenciaMinMs"/> (0 a 1).</summary>
    public const string LatenciaPropMax = "LATENCIA_PROP_MAX";

    /// <summary>Máxima longitud admitida de racha o alternancia de opciones, en ítems.</summary>
    public const string PatronLongitudMax = "PATRON_LONGITUD_MAX";

    /// <summary>Máxima diferencia admitida entre ítems directos e invertidos de una dimensión (0 a 1).</summary>
    public const string ConsistenciaDifMax = "CONSISTENCIA_DIF_MAX";
}

/// <summary>Respuesta de un ítem ya resuelta contra la opción elegida de ese ítem.</summary>
public sealed record RespuestaItemValidez(Item Item, OpcionRespuesta Opcion, int LatenciaMs);

/// <summary>Lo que recibe cada eslabón: un instrumento de la evaluación y sus respuestas, en orden de ítem.</summary>
public sealed class ContextoValidez
{
    public Instrumento Instrumento { get; }
    public IReadOnlyList<RespuestaItemValidez> Respuestas { get; }

    private ContextoValidez(Instrumento instrumento, IReadOnlyList<RespuestaItemValidez> respuestas)
    {
        Instrumento = instrumento;
        Respuestas = respuestas;
    }

    /// <summary>Toma solo las respuestas a ítems del instrumento con una opción de ese ítem, ordenadas por <see cref="Item.Orden"/>.</summary>
    public static ContextoValidez Crear(Instrumento instrumento, IEnumerable<Respuesta> respuestas)
    {
        ArgumentNullException.ThrowIfNull(instrumento);
        ArgumentNullException.ThrowIfNull(respuestas);

        var porItem = respuestas
            .GroupBy(r => r.ItemId)
            .ToDictionary(g => g.Key, g => g.Last());

        var resueltas = new List<RespuestaItemValidez>();
        foreach (var item in instrumento.Items.OrderBy(i => i.Orden))
        {
            if (!porItem.TryGetValue(item.Id, out var respuesta) || respuesta.OpcionRespuestaId is not { } opcionId) continue;
            var opcion = item.Opciones.FirstOrDefault(o => o.Id == opcionId);
            if (opcion is null) continue;
            resueltas.Add(new RespuestaItemValidez(item, opcion, respuesta.LatenciaMs));
        }

        return new ContextoValidez(instrumento, resueltas);
    }

    /// <summary>
    /// Busca el umbral del tipo indicado en el instrumento. Sin umbral, o con dos valores distintos para el mismo tipo,
    /// devuelve false y el motivo: el detector no marca.
    /// </summary>
    public bool TryObtenerUmbral(string tipo, out decimal valor, out string motivo)
    {
        var codigo = tipo.Trim().ToUpperInvariant();
        var valores = Instrumento.Umbrales
            .Where(u => u.Tipo == codigo)
            .Select(u => u.Valor)
            .Distinct()
            .ToList();

        valor = 0m;
        switch (valores.Count)
        {
            case 0:
                motivo = $"Sin umbral {codigo} definido para el instrumento";
                return false;
            case 1:
                valor = valores[0];
                motivo = "";
                return true;
            default:
                motivo = $"El instrumento define más de un valor para el umbral {codigo}";
                return false;
        }
    }
}

/// <summary>Salida de un eslabón. Se persiste como <see cref="ResultadoValidez"/>.</summary>
public sealed record ResultadoDeteccion(string Detector, decimal Valor, decimal Umbral, bool Marcado, string Detalle);

/// <summary>Eslabón de la cadena de detectores de validez (Chain of Responsibility).</summary>
public interface IDetectorValidez
{
    string Codigo { get; }
    IDetectorValidez? Siguiente { get; }
    void EnlazarSiguiente(IDetectorValidez? siguiente);

    /// <summary>Agrega su resultado y pasa el contexto al siguiente eslabón.</summary>
    void Procesar(ContextoValidez contexto, ICollection<ResultadoDeteccion> resultados);
}

/// <summary>
/// Esqueleto común de los eslabones. Si <see cref="Detectar"/> lanza, el eslabón registra un resultado
/// no evaluable (con el tipo de error, nunca su mensaje, para no arrastrar datos) y la cadena sigue.
/// </summary>
public abstract class DetectorValidezBase : IDetectorValidez
{
    public const string PrefijoNoEvaluable = "No evaluable: ";

    public abstract string Codigo { get; }
    public IDetectorValidez? Siguiente { get; private set; }

    public void EnlazarSiguiente(IDetectorValidez? siguiente) => Siguiente = siguiente;

    public void Procesar(ContextoValidez contexto, ICollection<ResultadoDeteccion> resultados)
    {
        ArgumentNullException.ThrowIfNull(contexto);
        ArgumentNullException.ThrowIfNull(resultados);

        resultados.Add(DetectarSinCortar(contexto));
        Siguiente?.Procesar(contexto, resultados);
    }

    protected abstract ResultadoDeteccion Detectar(ContextoValidez contexto);

    private ResultadoDeteccion DetectarSinCortar(ContextoValidez contexto)
    {
        try
        {
            return Detectar(contexto);
        }
        catch (Exception ex)
        {
            return NoEvaluable($"el detector falló durante el cálculo ({ex.GetType().Name}). Los demás detectores se ejecutaron igual.");
        }
    }

    protected ResultadoDeteccion NoEvaluable(string motivo) =>
        new(Codigo, 0m, 0m, false, PrefijoNoEvaluable + motivo);

    /// <summary>"Superar" es estrictamente mayor: un valor igual al umbral no marca (definición provisoria).</summary>
    protected ResultadoDeteccion CompararConUmbral(decimal valor, decimal umbral, string descripcion)
    {
        var marcado = valor > umbral;
        var conclusion = marcado
            ? $"Supera el umbral {Numero(umbral)}: se marca para revisión profesional."
            : $"No supera el umbral {Numero(umbral)}.";
        return new ResultadoDeteccion(Codigo, valor, umbral, marcado, $"{descripcion} {conclusion}");
    }

    protected ResultadoDeteccion CompararConUmbral(ContextoValidez contexto, string tipoUmbral, decimal valor, string descripcion) =>
        contexto.TryObtenerUmbral(tipoUmbral, out var umbral, out var motivo)
            ? CompararConUmbral(valor, umbral, descripcion)
            : new ResultadoDeteccion(Codigo, valor, 0m, false, $"{descripcion} {motivo}: no se marca.");

    protected static decimal Redondear(decimal valor) => Math.Round(valor, 4, MidpointRounding.AwayFromZero);

    protected static string Numero(decimal valor) => valor.ToString("0.####", CultureInfo.InvariantCulture);
}

/// <summary>
/// DESEABILIDAD_SOCIAL: promedio, sobre los ítems con <see cref="Item.EsDeseabilidadSocial"/>, de
/// (valor de la opción elegida / valor máximo de las opciones del ítem). Marca si supera el umbral DESEABILIDAD_SOCIAL.
/// </summary>
public sealed class DetectorDeseabilidadSocial : DetectorValidezBase
{
    public override string Codigo => CodigosDetectorValidez.DeseabilidadSocial;

    protected override ResultadoDeteccion Detectar(ContextoValidez contexto)
    {
        if (!contexto.Instrumento.Items.Any(i => i.EsDeseabilidadSocial))
            return NoEvaluable("el instrumento no tiene ítems de deseabilidad social.");

        var respuestas = contexto.Respuestas.Where(r => r.Item.EsDeseabilidadSocial).ToList();
        if (respuestas.Count == 0)
            return NoEvaluable("no hay respuestas a ítems de deseabilidad social.");

        var proporciones = new List<decimal>(respuestas.Count);
        foreach (var r in respuestas)
        {
            var maximo = r.Item.Opciones.Max(o => o.Valor);
            if (maximo <= 0m)
                return NoEvaluable($"el ítem {r.Item.Orden} tiene un valor máximo de opción no positivo ({Numero(maximo)}) y no se puede normalizar.");
            proporciones.Add(r.Opcion.Valor / maximo);
        }

        var valor = Redondear(proporciones.Average());
        var descripcion = $"Promedio de (valor elegido / valor máximo) en {respuestas.Count} ítems de deseabilidad social: {Numero(valor)}.";
        return CompararConUmbral(contexto, TiposUmbralValidez.DeseabilidadSocial, valor, descripcion);
    }
}

/// <summary>
/// LATENCIA: proporción de ítems respondidos con <see cref="Respuesta.LatenciaMs"/> estrictamente menor que
/// LATENCIA_MIN_MS. Marca si la proporción supera LATENCIA_PROP_MAX. Sin alguno de los dos umbrales, no es evaluable.
/// </summary>
public sealed class DetectorLatencia : DetectorValidezBase
{
    public override string Codigo => CodigosDetectorValidez.Latencia;

    protected override ResultadoDeteccion Detectar(ContextoValidez contexto)
    {
        var faltantes = new List<string>();
        if (!contexto.TryObtenerUmbral(TiposUmbralValidez.LatenciaMinMs, out var minimoMs, out var motivoMinimo)) faltantes.Add(motivoMinimo);
        if (!contexto.TryObtenerUmbral(TiposUmbralValidez.LatenciaPropMax, out var proporcionMaxima, out var motivoProporcion)) faltantes.Add(motivoProporcion);
        if (faltantes.Count > 0)
            return NoEvaluable(string.Join("; ", faltantes) + ".");

        var total = contexto.Respuestas.Count;
        if (total == 0)
            return NoEvaluable("no hay respuestas para analizar.");

        var rapidas = contexto.Respuestas.Count(r => r.LatenciaMs < minimoMs);
        var valor = Redondear((decimal)rapidas / total);
        var descripcion = $"{rapidas} de {total} ítems respondidos en menos de {Numero(minimoMs)} ms (proporción {Numero(valor)}).";
        return CompararConUmbral(valor, proporcionMaxima, descripcion);
    }
}

/// <summary>
/// PATRON_MECANICO: la mayor longitud entre la racha más larga de la misma opción y la alternancia estricta
/// más larga entre dos opciones, en orden de ítem. La "misma opción" es la misma posición en la escala
/// (<see cref="OpcionRespuesta.Orden"/>), porque cada ítem tiene sus propias opciones. Marca si supera PATRON_LONGITUD_MAX.
/// </summary>
public sealed class DetectorPatronMecanico : DetectorValidezBase
{
    public override string Codigo => CodigosDetectorValidez.PatronMecanico;

    protected override ResultadoDeteccion Detectar(ContextoValidez contexto)
    {
        var secuencia = contexto.Respuestas.Select(r => r.Opcion.Orden).ToList();
        if (secuencia.Count == 0)
            return NoEvaluable("no hay respuestas para analizar.");

        var racha = RachaMasLarga(secuencia);
        var alternancia = AlternanciaMasLarga(secuencia);
        var valor = Math.Max(racha, alternancia);
        var patron = racha == alternancia
            ? "racha y alternancia empatan"
            : racha > alternancia ? "racha de la misma opción" : "alternancia entre dos opciones";

        var descripcion = $"Racha más larga de la misma opción: {racha}; alternancia estricta más larga entre dos opciones: {alternancia}. Patrón de mayor longitud: {patron} ({valor} ítems).";
        return CompararConUmbral(contexto, TiposUmbralValidez.PatronLongitudMax, valor, descripcion);
    }

    public static int RachaMasLarga(IReadOnlyList<int> secuencia)
    {
        if (secuencia.Count == 0) return 0;
        int mejor = 1, actual = 1;
        for (var i = 1; i < secuencia.Count; i++)
        {
            actual = secuencia[i] == secuencia[i - 1] ? actual + 1 : 1;
            mejor = Math.Max(mejor, actual);
        }
        return mejor;
    }

    /// <summary>Tramo más largo de la forma a, b, a, b, ... con a ≠ b. Un solo ítem cuenta 1.</summary>
    public static int AlternanciaMasLarga(IReadOnlyList<int> secuencia)
    {
        if (secuencia.Count == 0) return 0;
        int mejor = 1, actual = 1;
        for (var i = 1; i < secuencia.Count; i++)
        {
            if (secuencia[i] == secuencia[i - 1]) actual = 1;
            else if (actual >= 2 && secuencia[i] == secuencia[i - 2]) actual++;
            else actual = 2;
            mejor = Math.Max(mejor, actual);
        }
        return mejor;
    }
}

/// <summary>
/// CONSISTENCIA_INTERNA (definición del equipo, ficticia, ADR 0006): por dimensión con ítems directos e invertidos,
/// |promedio de n en directos - promedio de (1 - n) en invertidos|, con n = (v - mín) / (máx - mín) del ítem.
/// El valor es la mayor diferencia entre dimensiones. Marca si supera CONSISTENCIA_DIF_MAX.
/// </summary>
public sealed class DetectorConsistenciaInterna : DetectorValidezBase
{
    public override string Codigo => CodigosDetectorValidez.ConsistenciaInterna;

    protected override ResultadoDeteccion Detectar(ContextoValidez contexto)
    {
        var directos = new Dictionary<Guid, List<decimal>>();
        var invertidos = new Dictionary<Guid, List<decimal>>();

        foreach (var r in contexto.Respuestas)
        {
            var minimo = r.Item.Opciones.Min(o => o.Valor);
            var maximo = r.Item.Opciones.Max(o => o.Valor);
            if (maximo <= minimo) continue;
            var n = (r.Opcion.Valor - minimo) / (maximo - minimo);

            foreach (var clave in r.Item.Claves)
            {
                var destino = clave.Invertido ? invertidos : directos;
                if (!destino.TryGetValue(clave.DimensionId, out var lista)) destino[clave.DimensionId] = lista = [];
                lista.Add(clave.Invertido ? 1m - n : n);
            }
        }

        var candidatas = directos.Keys.Where(invertidos.ContainsKey).ToList();
        if (candidatas.Count == 0)
            return NoEvaluable("ninguna dimensión tiene ítems directos e invertidos respondidos.");

        var peor = candidatas
            .Select(d => (Dimension: d, Dif: Math.Abs(directos[d].Average() - invertidos[d].Average())))
            .OrderByDescending(x => x.Dif)
            .First();

        var nombre = contexto.Instrumento.Dimensiones.FirstOrDefault(d => d.Id == peor.Dimension)?.Codigo ?? "?";
        var valor = Redondear(peor.Dif);
        var descripcion = $"Mayor diferencia entre ítems directos e invertidos: {Numero(valor)} en la dimensión {nombre} ({candidatas.Count} dimensiones evaluadas).";
        return CompararConUmbral(contexto, TiposUmbralValidez.ConsistenciaDifMax, valor, descripcion);
    }
}

/// <summary>Arma y ejecuta la cadena. El orden de los eslabones no cambia los resultados: cada uno es independiente.</summary>
public static class CadenaDetectoresValidez
{
    /// <summary>Los cuatro eslabones vigentes, en el orden de registro por defecto.</summary>
    public static IReadOnlyList<IDetectorValidez> PorDefecto() =>
    [
        new DetectorDeseabilidadSocial(),
        new DetectorLatencia(),
        new DetectorPatronMecanico(),
        new DetectorConsistenciaInterna(),
    ];

    /// <summary>Enlaza los detectores en el orden recibido y devuelve el primero (null si no hay ninguno).</summary>
    public static IDetectorValidez? Enlazar(IEnumerable<IDetectorValidez> detectores)
    {
        ArgumentNullException.ThrowIfNull(detectores);
        var lista = detectores.ToList();

        var repetido = lista.GroupBy(d => d.Codigo, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (repetido is not null)
            throw new ArgumentException($"El detector '{repetido.Key}' está registrado más de una vez en la cadena.", nameof(detectores));

        for (var i = 0; i < lista.Count; i++)
            lista[i].EnlazarSiguiente(i + 1 < lista.Count ? lista[i + 1] : null);

        return lista.FirstOrDefault();
    }

    public static IReadOnlyList<ResultadoDeteccion> Ejecutar(IDetectorValidez? primero, ContextoValidez contexto)
    {
        var resultados = new List<ResultadoDeteccion>();
        primero?.Procesar(contexto, resultados);
        return resultados;
    }
}
