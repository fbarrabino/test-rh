using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TestRH.Application.IA;

/// <summary>
/// Lenguaje prohibido en lo que devuelve la IA (contratos-ia.md §4, ADR 0007): en minúsculas, sin tildes,
/// por palabra completa y también en plural. Es una red de seguridad, no una garantía: decide el reclutador.
/// </summary>
public static class GuardarrailContenidoIA
{
    private static readonly string[] Comunes =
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

    private static readonly string[] SoloReporte =
        ["puesto", "vacante", "requerido", "brecha", "coincidencia", "resultado del proceso", "seleccionado"];

    private static readonly Regex Informe = Armar(Comunes);
    private static readonly Regex Reporte = Armar([.. Comunes, .. SoloReporte]);

    /// <summary>Primer término prohibido encontrado, ya normalizado, o null. Nunca devuelve el texto de la IA.</summary>
    public static string? Buscar(TipoSalidaIA tipo, IEnumerable<string> textos)
    {
        var prohibido = tipo == TipoSalidaIA.ReporteDevolutivo ? Reporte : Informe;
        foreach (var texto in textos)
            if (prohibido.Match(Normalizar(texto)) is { Success: true } m) return m.Value;
        return null;
    }

    private static Regex Armar(IEnumerable<string> terminos) => new(
        $@"\b(?:{string.Join('|', terminos.Select(t => Regex.Escape(Normalizar(t)).Replace(@"\ ", @"\s+")))})s?\b",
        RegexOptions.CultureInvariant);

    private static string Normalizar(string texto)
    {
        var sb = new StringBuilder(texto.Length);
        foreach (var c in texto.ToLowerInvariant().Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(c);
        return sb.ToString();
    }
}
