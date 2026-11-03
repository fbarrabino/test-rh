using TestRH.Application.IA;

namespace TestRH.Application.Tests;

// Textos ficticios.
public class GuardarrailContenidoIATests
{
    private static string? Informe(params string[] textos) => GuardarrailContenidoIA.Buscar(TipoSalidaIA.InformePerfil, textos);
    private static string? Reporte(params string[] textos) => GuardarrailContenidoIA.Buscar(TipoSalidaIA.ReporteDevolutivo, textos);

    [Theory]
    [InlineData("La persona resulta apta para el rol.", "apta")]
    [InlineData("Perfil IDÓNEO para la tarea.", "idoneo")]
    [InlineData("Es el mejor candidato de la terna.", "el mejor candidato")]
    [InlineData("Se recomienda   contratar sin demoras.", "se recomienda   contratar")]
    [InlineData("Sugiere un trastorno de ansiedad.", "trastorno")]
    [InlineData("Podría tratarse de TDAH.", "tdah")]
    [InlineData("Criterios del CIE-10.", "cie-10")]
    [InlineData("Ninguno de los perfiles es apto.", "apto")]
    [InlineData("No se observan diagnósticos previos.", "diagnosticos")]
    public void Detecta_lenguaje_prohibido_sin_importar_mayusculas_tildes_ni_plural(string texto, string termino)
    {
        Assert.Equal(termino, Informe(texto));
    }

    [Theory]
    [InlineData("Muestra aptitud para coordinar equipos.")]
    [InlineData("Se adaptó rápido a los cambios del proyecto.")]
    [InlineData("Organización dentro del rango requerido.")]
    [InlineData("Tolerancia a la presión con una brecha respecto del puesto.")]
    public void No_marca_palabras_que_solo_contienen_un_termino_ni_el_vocabulario_propio_del_informe(string texto)
    {
        Assert.Null(Informe(texto));
    }

    [Theory]
    [InlineData("Tu perfil se ajusta al puesto.", "puesto")]
    [InlineData("Quedaste seleccionado.", "seleccionado")]
    [InlineData("Hay una brecha en planificación.", "brecha")]
    [InlineData("El resultado del proceso se informa aparte.", "resultado del proceso")]
    public void El_reporte_devolutivo_ademas_no_puede_hablar_del_puesto_ni_del_resultado(string texto, string termino)
    {
        Assert.Equal(termino, Reporte(texto));
    }

    [Fact]
    public void Revisa_todos_los_textos_y_devuelve_el_primer_termino()
    {
        Assert.Equal("aprobado", Informe("Resumen sin problemas.", "Descripción neutra.", "Quedó aprobado."));
        Assert.Null(Informe("Resumen sin problemas.", "Descripción neutra."));
    }
}
