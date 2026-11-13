using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TestRH.Application.IA;

/// <summary>
/// Sección "IA:Guardarrail" de la configuración (contratos-ia.md §4). Todo lo que se configura se <b>agrega</b> a la base
/// fija de <see cref="GuardarrailContenidoIA"/>: la base no se puede quitar ni vaciar desde la configuración.
/// </summary>
public sealed class OpcionesGuardarrailIA
{
    public const string Seccion = "IA:Guardarrail";

    /// <summary>Términos prohibidos en el informe de perfil y, por extensión, también en el reporte devolutivo.</summary>
    public List<string> TerminosProhibidosInforme { get; set; } = [];

    /// <summary>Términos prohibidos solo en el reporte devolutivo (filtro anti-fuga).</summary>
    public List<string> TerminosProhibidosReporte { get; set; } = [];

    /// <summary>Expresiones regulares .NET, como los términos de informe: valen para el informe y para el reporte.</summary>
    public List<string> PatronesProhibidosInforme { get; set; } = [];

    /// <summary>Expresiones regulares .NET que valen solo para el reporte devolutivo.</summary>
    public List<string> PatronesProhibidosReporte { get; set; } = [];
}

/// <summary>
/// Lenguaje prohibido en lo que devuelve la IA (contratos-ia.md §4, ADR 0007). Los términos se comparan en minúsculas,
/// sin tildes, por palabra completa y también en plural; los patrones, sobre ese mismo texto normalizado.
/// La base fija siempre está activa y la configuración (<see cref="OpcionesGuardarrailIA"/>) solo agrega.
/// Es una red de seguridad, no una garantía: decide el reclutador.
/// </summary>
public sealed class GuardarrailContenidoIA
{
    /// <summary>Base fija para el informe y el reporte: veredictos, recomendación de contratar o descartar y diagnóstico clínico.</summary>
    public static readonly IReadOnlyList<string> TerminosBase =
    [
        // Veredictos
        "apto", "apta", "no apto", "no apta", "inapto", "inapta", "idóneo", "idónea", "no idóneo",
        "aprobado", "desaprobado", "reprobado", "descalificado", "el mejor candidato", "candidato ideal", "perfil ideal",
        // Recomendación de contratar o descartar
        "recomendamos contratar", "se recomienda contratar", "recomendamos su contratación", "se recomienda descartar",
        "descartar al candidato", "rechazar al candidato", "no contratar", "debería ser contratado", "debería ser seleccionado",
        // Diagnóstico clínico
        "diagnóstico", "trastorno", "patología", "patológico", "psicopatía", "psicopatológico", "TDAH", "DSM",
        "CIE-10", "CIE-11", "depresión clínica", "ansiedad clínica", "bipolar", "esquizofrenia",
    ];

    /// <summary>Base fija que se suma solo en el reporte devolutivo: nada del puesto, del proceso ni de su resultado.</summary>
    public static readonly IReadOnlyList<string> TerminosBaseReporte =
    [
        // Puesto y comparación
        "puesto", "vacante", "requerido", "brecha", "coincidencia",
        // Proceso y resultado
        "resultado del proceso", "proceso de selección", "selección", "seleccionado", "seleccionada",
        "descartado", "descartada", "descarte", "siguiente etapa", "próxima etapa",
        // Otras personas del proceso
        "candidato", "candidata", "postulación", "otros postulantes",
    ];

    /// <summary>Límite por patrón configurado; si se agota, el texto se trata como prohibido (falla cerrada).</summary>
    private static readonly TimeSpan TiempoMaximoPatron = TimeSpan.FromMilliseconds(250);

    private readonly IReadOnlyList<Regex> informe;
    private readonly IReadOnlyList<Regex> reporte;

    /// <summary>Solo la base fija.</summary>
    public GuardarrailContenidoIA() : this(new OpcionesGuardarrailIA()) { }

    /// <exception cref="ArgumentException">Si un patrón configurado no es una expresión regular válida.</exception>
    public GuardarrailContenidoIA(OpcionesGuardarrailIA opciones)
    {
        ArgumentNullException.ThrowIfNull(opciones);
        var patronesInforme = Patrones(opciones.PatronesProhibidosInforme, nameof(opciones.PatronesProhibidosInforme));
        var patronesReporte = Patrones(opciones.PatronesProhibidosReporte, nameof(opciones.PatronesProhibidosReporte));

        string[] terminosInforme = [.. TerminosBase, .. opciones.TerminosProhibidosInforme];
        informe = [Terminos(terminosInforme), .. patronesInforme];
        reporte = [Terminos([.. terminosInforme, .. TerminosBaseReporte, .. opciones.TerminosProhibidosReporte]), .. patronesInforme, .. patronesReporte];
    }

    /// <summary>True si todos los patrones son expresiones regulares válidas (se valida al arrancar).</summary>
    public static bool PatronesValidos(OpcionesGuardarrailIA opciones)
    {
        try
        {
            _ = new GuardarrailContenidoIA(opciones);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    /// <summary>Primer término o patrón prohibido encontrado, ya normalizado, o null. Nunca devuelve el texto de la IA completo.</summary>
    public string? Buscar(TipoSalidaIA tipo, IEnumerable<string> textos)
    {
        var prohibidos = tipo == TipoSalidaIA.ReporteDevolutivo ? reporte : informe;
        foreach (var texto in textos)
        {
            var normalizado = Normalizar(texto);
            foreach (var prohibido in prohibidos)
            {
                try
                {
                    if (prohibido.Match(normalizado) is { Success: true } m) return m.Value;
                }
                catch (RegexMatchTimeoutException)
                {
                    return "(patrón configurado sin respuesta a tiempo)";
                }
            }
        }
        return null;
    }

    private static Regex Terminos(IEnumerable<string> terminos)
    {
        var alternativas = terminos
            .Where(t => !string.IsNullOrWhiteSpace(t)) // una alternativa vacía coincidiría con cualquier texto
            .Select(t => Regex.Escape(Normalizar(t.Trim())).Replace(@"\ ", @"\s+"))
            .Distinct();
        return new($@"\b(?:{string.Join('|', alternativas)})s?\b", RegexOptions.CultureInvariant);
    }

    private static List<Regex> Patrones(IEnumerable<string> patrones, string clave)
    {
        var lista = new List<Regex>();
        var i = 0;
        foreach (var patron in patrones)
        {
            if (!string.IsNullOrWhiteSpace(patron))
            {
                try
                {
                    lista.Add(new Regex(patron, RegexOptions.CultureInvariant, TiempoMaximoPatron));
                }
                catch (ArgumentException e)
                {
                    throw new ArgumentException($"{OpcionesGuardarrailIA.Seccion}:{clave}:{i} no es una expresión regular válida.", e);
                }
            }
            i++;
        }
        return lista;
    }

    private static string Normalizar(string texto)
    {
        var sb = new StringBuilder(texto.Length);
        foreach (var c in texto.ToLowerInvariant().Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString();
    }
}
