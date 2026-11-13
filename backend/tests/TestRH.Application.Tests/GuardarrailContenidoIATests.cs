using TestRH.Application.IA;

namespace TestRH.Application.Tests;

// Textos ficticios.
public class GuardarrailContenidoIATests
{
    private static readonly GuardarrailContenidoIA SoloBase = new();

    private static string? Informe(params string[] textos) => SoloBase.Buscar(TipoSalidaIA.InformePerfil, textos);
    private static string? Reporte(params string[] textos) => SoloBase.Buscar(TipoSalidaIA.ReporteDevolutivo, textos);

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

    [Theory]
    [InlineData("Avanzás a la siguiente etapa.", "siguiente etapa")]
    [InlineData("El proceso de selección sigue.", "proceso de seleccion")]
    [InlineData("Quedaste descartada.", "descartada")]
    [InlineData("Te comparamos con otros candidatos.", "candidatos")]
    [InlineData("Tu postulación avanza.", "postulacion")]
    public void El_reporte_tampoco_puede_hablar_del_proceso_ni_de_otras_personas(string texto, string termino)
    {
        Assert.Equal(termino, Reporte(texto));
    }

    [Fact]
    public void Sin_configuracion_la_base_sigue_activa_y_el_reporte_hereda_la_del_informe()
    {
        var sinConfigurar = new GuardarrailContenidoIA(new OpcionesGuardarrailIA());

        Assert.Equal("apto", sinConfigurar.Buscar(TipoSalidaIA.InformePerfil, ["Es apto."]));
        Assert.Equal("apto", sinConfigurar.Buscar(TipoSalidaIA.ReporteDevolutivo, ["Es apto."]));
        Assert.Equal("puesto", sinConfigurar.Buscar(TipoSalidaIA.ReporteDevolutivo, ["Encaja con el puesto."]));
        Assert.Null(sinConfigurar.Buscar(TipoSalidaIA.InformePerfil, ["Encaja con el puesto."]));
    }

    [Fact]
    public void Un_termino_agregado_por_configuracion_bloquea_con_las_mismas_reglas_y_no_quita_la_base()
    {
        var g = new GuardarrailContenidoIA(new OpcionesGuardarrailIA
        {
            TerminosProhibidosInforme = ["perfil estrella"],
            TerminosProhibidosReporte = ["terna"],
        });

        Assert.Equal("perfil   estrellas", g.Buscar(TipoSalidaIA.InformePerfil, ["Son PERFIL   ESTRELLAS."])); // mayúsculas, espacios y plural
        Assert.Equal("perfil estrella", g.Buscar(TipoSalidaIA.ReporteDevolutivo, ["Tenés un perfil estrella."])); // lo del informe vale en el reporte
        Assert.Equal("terna", g.Buscar(TipoSalidaIA.ReporteDevolutivo, ["Quedaste en la terna."]));
        Assert.Null(g.Buscar(TipoSalidaIA.InformePerfil, ["Quedaste en la terna."])); // lo del reporte no toca el informe
        Assert.Equal("apto", g.Buscar(TipoSalidaIA.InformePerfil, ["Es apto."])); // la base sigue
    }

    [Fact]
    public void Un_patron_configurado_se_aplica_sobre_el_texto_normalizado()
    {
        var g = new GuardarrailContenidoIA(new OpcionesGuardarrailIA
        {
            PatronesProhibidosInforme = [@"\bpuntaje\s+de\s+\d+"],
            PatronesProhibidosReporte = [@"\bfuiste\s+elegid[oa]\b"],
        });

        Assert.Equal("puntaje de 42", g.Buscar(TipoSalidaIA.InformePerfil, ["Obtuvo un PUNTAJE de 42."]));
        Assert.Equal("fuiste elegida", g.Buscar(TipoSalidaIA.ReporteDevolutivo, ["Fuiste elegida."]));
        Assert.Null(g.Buscar(TipoSalidaIA.InformePerfil, ["Fuiste elegida."]));
    }

    [Fact]
    public void Los_terminos_vacios_de_la_configuracion_se_ignoran_y_no_bloquean_todo()
    {
        var g = new GuardarrailContenidoIA(new OpcionesGuardarrailIA { TerminosProhibidosReporte = ["", "  "], PatronesProhibidosReporte = [""] });

        Assert.Null(g.Buscar(TipoSalidaIA.ReporteDevolutivo, ["Solés organizarte por prioridades."]));
    }

    [Fact]
    public void Un_patron_invalido_se_rechaza_al_construir_y_nombra_la_clave()
    {
        var opciones = new OpcionesGuardarrailIA { PatronesProhibidosReporte = ["valido", "(sin-cerrar"] };

        var error = Assert.Throws<ArgumentException>(() => new GuardarrailContenidoIA(opciones));
        Assert.Contains("IA:Guardarrail:PatronesProhibidosReporte:1", error.Message);
        Assert.False(GuardarrailContenidoIA.PatronesValidos(opciones));
        Assert.True(GuardarrailContenidoIA.PatronesValidos(new OpcionesGuardarrailIA()));
    }

    [Fact]
    public void Revisa_todos_los_textos_y_devuelve_el_primer_termino()
    {
        Assert.Equal("aprobado", Informe("Resumen sin problemas.", "Descripción neutra.", "Quedó aprobado."));
        Assert.Null(Informe("Resumen sin problemas.", "Descripción neutra."));
    }
}
