using System.Globalization;
using System.Text.Json;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Tests.ValidacionMotor;

/// <summary>
/// EVA-03: ejecuta los casos FICTICIOS de casos.json contra el motor y compara de forma exacta (decimal ==, sin tolerancia).
/// Los esperados se calcularon a mano; este test nunca los genera ni los ajusta.
/// </summary>
public class EjecutorCasosValidacionTests
{
    private const string Ficticio = "FICTICIO";
    private const int CantidadCasos = 20;
    private static readonly DateTime FechaFija = new(2026, 11, 12, 12, 0, 0, DateTimeKind.Utc);
    private static readonly string RutaCasos = Path.Combine(InstrumentosFicticios.Carpeta, "casos.json");

    public static TheoryData<string> IdsDeCasos()
    {
        var datos = new TheoryData<string>();
        foreach (var caso in Casos().EnumerateArray()) datos.Add(Texto(caso, "id", "(sin id)"));
        return datos;
    }

    [Theory]
    [MemberData(nameof(IdsDeCasos))]
    public async Task El_motor_coincide_exactamente_con_el_calculo_manual(string id)
    {
        var caso = BuscarCaso(id);
        var estructura = ValidarEstructura(caso, id);
        Assert.True(estructura.Count == 0, $"Caso {id} mal definido:\n- {string.Join("\n- ", estructura)}");

        var instrumento = await InstrumentosFicticios.ImportarAsync(Texto(caso, "instrumento", id));
        var discrepancias = Comparar(id, caso, instrumento);

        Assert.True(discrepancias.Count == 0,
            $"Caso {id}: {discrepancias.Count} discrepancia(s) entre el cálculo manual y el motor:\n- {string.Join("\n- ", discrepancias)}");
    }

    [Fact]
    public void El_archivo_tiene_exactamente_20_casos_todos_ficticios_con_ids_unicos()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(RutaCasos));
        Assert.Equal(Ficticio, doc.RootElement.GetProperty("origen").GetString());

        var casos = doc.RootElement.GetProperty("casos").EnumerateArray().ToList();
        Assert.Equal(CantidadCasos, casos.Count);
        Assert.All(casos, c => Assert.Equal(Ficticio, c.TryGetProperty("origen", out var o) ? o.GetString() : null));

        var ids = casos.Select(c => Texto(c, "id", "")).ToList();
        Assert.DoesNotContain("", ids);
        Assert.Equal(ids.Count, ids.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Todos_los_casos_tienen_esperado_completo_y_derivacion_manual()
    {
        var problemas = Casos().EnumerateArray()
            .SelectMany(c => ValidarEstructura(c, Texto(c, "id", "(sin id)")).Select(p => $"{Texto(c, "id", "(sin id)")}: {p}"))
            .ToList();

        Assert.True(problemas.Count == 0, $"Casos mal definidos:\n- {string.Join("\n- ", problemas)}");
    }

    [Fact]
    public void Cada_estrategia_tiene_al_menos_6_casos_y_hay_un_incompleto_por_estrategia()
    {
        var casos = Casos().EnumerateArray().ToList();
        foreach (var tipo in TiposCorreccion.Todos)
        {
            var deTipo = casos.Where(c => Texto(c, "estrategia", "") == tipo).ToList();
            Assert.True(deTipo.Count >= 6, $"{tipo}: solo {deTipo.Count} casos.");
            Assert.Contains(deTipo, c => c.TryGetProperty("errorEsperado", out _));
        }
    }

    [Theory]
    [InlineData("FICT-SUMA-01", TiposCorreccion.SumaSimple)]
    [InlineData("FICT-POND-01", TiposCorreccion.SumaPonderada)]
    [InlineData("FICT-PROM-01", TiposCorreccion.PromedioDimension)]
    public async Task Los_instrumentos_son_ficticios_chicos_y_entran_por_la_importacion_C12(string codigo, string tipo)
    {
        var plantilla = InstrumentosFicticios.LeerPlantilla(codigo);
        Assert.Equal(Ficticio, plantilla.Origen);
        Assert.StartsWith("FICT-", plantilla.Instrumento.Codigo);

        var instrumento = await InstrumentosFicticios.ImportarAsync(codigo);
        Assert.Equal(codigo, instrumento.Codigo);
        Assert.Equal(tipo, instrumento.TipoCorreccion);
        Assert.InRange(instrumento.Dimensiones.Count, 3, 4);
        Assert.InRange(instrumento.Items.Count, 6, 12);
        Assert.All(instrumento.Items, i => Assert.NotEmpty(i.Claves));
        Assert.All(instrumento.Dimensiones, d => Assert.NotEmpty(d.Baremos));
    }

    // ---------- Comparación ----------

    private static List<string> Comparar(string id, JsonElement caso, Instrumento instrumento)
    {
        var discrepancias = new List<string>();
        var respuestas = ArmarRespuestas(caso, instrumento);
        var estrategia = CorrectorFactory.PorDefecto().Resolver(instrumento.TipoCorreccion);

        if (Texto(caso, "estrategia", "") != instrumento.TipoCorreccion)
            discrepancias.Add($"estrategia: el caso declara '{Texto(caso, "estrategia", "")}' y el instrumento usa '{instrumento.TipoCorreccion}'");

        ResultadoCorreccion resultado;
        try
        {
            resultado = estrategia.Corregir(Guid.NewGuid(), instrumento, respuestas, FechaFija);
        }
        catch (InvalidOperationException ex)
        {
            if (caso.TryGetProperty("errorEsperado", out var error))
            {
                if (ex.Message != error.GetString())
                    discrepancias.Add($"error: esperado «{error.GetString()}», obtenido «{ex.Message}»");
            }
            else
            {
                discrepancias.Add($"error: no se esperaba error, obtenido «{ex.Message}»");
            }
            return discrepancias;
        }

        if (caso.TryGetProperty("errorEsperado", out var errorNoOcurrido))
        {
            discrepancias.Add($"error: esperado «{errorNoOcurrido.GetString()}», obtenido: corrección sin error");
            return discrepancias;
        }

        var esperado = caso.GetProperty("esperado");
        var ordenPorItem = instrumento.Items.ToDictionary(i => i.Id, i => i.Orden);
        var codigoPorDimension = instrumento.Dimensiones.ToDictionary(d => d.Id, d => d.Codigo);

        // Ítems
        var itemsObtenidos = resultado.Puntajes.Where(p => p.Nivel == NivelesPuntaje.Item)
            .ToDictionary(p => ordenPorItem[p.ItemId!.Value].ToString(CultureInfo.InvariantCulture), p => p.ValorBruto);
        foreach (var item in esperado.GetProperty("items").EnumerateObject())
        {
            if (!itemsObtenidos.TryGetValue(item.Name, out var obtenido))
                discrepancias.Add($"item {item.Name}: esperado {item.Value.GetDecimal()}, obtenido: sin puntaje");
            else if (obtenido != item.Value.GetDecimal())
                discrepancias.Add($"item {item.Name}: esperado {item.Value.GetDecimal()}, obtenido {obtenido}");
        }
        foreach (var sobrante in itemsObtenidos.Keys.Except(esperado.GetProperty("items").EnumerateObject().Select(p => p.Name)))
            discrepancias.Add($"item {sobrante}: el motor lo puntúa pero el caso no lo espera");

        // Dimensiones, percentil y descriptor
        var dimsObtenidas = resultado.Puntajes.Where(p => p.Nivel == NivelesPuntaje.Dimension)
            .ToDictionary(p => codigoPorDimension[p.DimensionId!.Value], p => p);
        foreach (var dim in esperado.GetProperty("dimensiones").EnumerateObject())
        {
            if (!dimsObtenidas.TryGetValue(dim.Name, out var obtenido))
            {
                discrepancias.Add($"dimension {dim.Name}: esperada, obtenido: sin puntaje");
                continue;
            }

            var brutoEsperado = dim.Value.GetProperty("bruto").GetDecimal();
            if (obtenido.ValorBruto != brutoEsperado)
                discrepancias.Add($"dimension {dim.Name}.bruto: esperado {brutoEsperado}, obtenido {obtenido.ValorBruto}");

            var percentilEsperado = DecimalONulo(dim.Value.GetProperty("percentil"));
            if (obtenido.Percentil != percentilEsperado)
                discrepancias.Add($"dimension {dim.Name}.percentil: esperado {Mostrar(percentilEsperado)}, obtenido {Mostrar(obtenido.Percentil)}");

            var descriptorEsperado = dim.Value.GetProperty("descriptor").ValueKind == JsonValueKind.Null
                ? null
                : dim.Value.GetProperty("descriptor").GetString();
            var descriptorObtenido = resultado.DescriptoresPorDimension.GetValueOrDefault(obtenido.DimensionId!.Value);
            if (descriptorObtenido != descriptorEsperado)
                discrepancias.Add($"dimension {dim.Name}.descriptor: esperado {descriptorEsperado ?? "null"}, obtenido {descriptorObtenido ?? "null"}");
        }
        foreach (var sobrante in dimsObtenidas.Keys.Except(esperado.GetProperty("dimensiones").EnumerateObject().Select(p => p.Name)))
            discrepancias.Add($"dimension {sobrante}: el motor la puntúa pero el caso no la espera");

        // Total
        var totalEsperado = esperado.GetProperty("total").GetDecimal();
        var totales = resultado.Puntajes.Where(p => p.Nivel == NivelesPuntaje.Total).ToList();
        if (totales.Count != 1)
            discrepancias.Add($"total: esperado un único puntaje total, obtenidos {totales.Count}");
        else if (totales[0].ValorBruto != totalEsperado)
            discrepancias.Add($"total: esperado {totalEsperado}, obtenido {totales[0].ValorBruto}");

        return discrepancias;
    }

    private static List<RespuestaEntrada> ArmarRespuestas(JsonElement caso, Instrumento instrumento)
    {
        var respuestas = new List<RespuestaEntrada>();
        foreach (var r in caso.GetProperty("respuestas").EnumerateArray())
        {
            var orden = r.GetProperty("item").GetInt32();
            var item = instrumento.Items.SingleOrDefault(i => i.Orden == orden)
                ?? throw new InvalidDataException($"El caso responde el ítem {orden}, que no existe en {instrumento.Codigo}.");

            var opcion = r.GetProperty("opcion");
            if (opcion.ValueKind == JsonValueKind.Null)
            {
                respuestas.Add(new RespuestaEntrada(item.Id, null));
                continue;
            }

            var ordenOpcion = opcion.GetInt32();
            var elegida = item.Opciones.SingleOrDefault(o => o.Orden == ordenOpcion)
                ?? throw new InvalidDataException($"El ítem {orden} de {instrumento.Codigo} no tiene la opción {ordenOpcion}.");
            respuestas.Add(new RespuestaEntrada(item.Id, elegida.Id));
        }
        return respuestas;
    }

    // ---------- Validación estricta del archivo: falla en voz alta si falta algo ----------

    private static List<string> ValidarEstructura(JsonElement caso, string id)
    {
        var p = new List<string>();
        foreach (var campo in new[] { "id", "origen", "instrumento", "estrategia", "prueba", "descripcion" })
            if (Texto(caso, campo, "") == "") p.Add($"falta o está vacío '{campo}'");
        if (Texto(caso, "origen", "") is var o && o != "" && o != Ficticio) p.Add($"origen '{o}' (debe ser {Ficticio})");

        if (!caso.TryGetProperty("respuestas", out var resp) || resp.ValueKind != JsonValueKind.Array || resp.GetArrayLength() == 0)
            p.Add("falta 'respuestas' o está vacío");
        else
            foreach (var r in resp.EnumerateArray())
                if (!r.TryGetProperty("item", out var it) || it.ValueKind != JsonValueKind.Number || !r.TryGetProperty("opcion", out var op)
                    || op.ValueKind is not (JsonValueKind.Number or JsonValueKind.Null))
                    p.Add("una respuesta no tiene 'item' numérico y 'opcion' (número o null)");

        if (!caso.TryGetProperty("derivacion", out var der) || der.ValueKind != JsonValueKind.Array || der.GetArrayLength() == 0
            || der.EnumerateArray().Any(l => l.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(l.GetString())))
            p.Add("falta la 'derivacion' manual o tiene líneas vacías");

        var tieneEsperado = caso.TryGetProperty("esperado", out var esp);
        var tieneError = caso.TryGetProperty("errorEsperado", out var err);
        if (tieneEsperado == tieneError) p.Add("debe tener exactamente uno de 'esperado' o 'errorEsperado'");
        if (tieneError && (err.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(err.GetString())))
            p.Add("'errorEsperado' vacío");
        if (!tieneEsperado || esp.ValueKind != JsonValueKind.Object) return p;

        if (!esp.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Object || !items.EnumerateObject().Any())
            p.Add("falta 'esperado.items'");
        else if (items.EnumerateObject().Any(i => i.Value.ValueKind != JsonValueKind.Number))
            p.Add("un ítem esperado no es numérico");
        else if (caso.TryGetProperty("respuestas", out var rs) && rs.ValueKind == JsonValueKind.Array && items.EnumerateObject().Count() != rs.GetArrayLength())
            p.Add("la cantidad de ítems esperados no coincide con la de respuestas");

        if (!esp.TryGetProperty("dimensiones", out var dims) || dims.ValueKind != JsonValueKind.Object || !dims.EnumerateObject().Any())
            p.Add("falta 'esperado.dimensiones'");
        else
            foreach (var d in dims.EnumerateObject())
            {
                if (!d.Value.TryGetProperty("bruto", out var b) || b.ValueKind != JsonValueKind.Number)
                    p.Add($"dimensión {d.Name}: falta 'bruto' numérico");
                // percentil y descriptor deben figurar siempre; null solo de forma explícita.
                if (!d.Value.TryGetProperty("percentil", out var pc) || pc.ValueKind is not (JsonValueKind.Number or JsonValueKind.Null))
                    p.Add($"dimensión {d.Name}: falta 'percentil' (número o null explícito)");
                if (!d.Value.TryGetProperty("descriptor", out var ds) || ds.ValueKind is not (JsonValueKind.String or JsonValueKind.Null)
                    || (ds.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(ds.GetString())))
                    p.Add($"dimensión {d.Name}: falta 'descriptor' (texto o null explícito)");
                else if (pc.ValueKind is JsonValueKind.Number or JsonValueKind.Null
                    && (pc.ValueKind == JsonValueKind.Null) != (ds.ValueKind == JsonValueKind.Null))
                    p.Add($"dimensión {d.Name}: percentil y descriptor deben ser null juntos");
            }

        if (!esp.TryGetProperty("total", out var t) || t.ValueKind != JsonValueKind.Number)
            p.Add("falta 'esperado.total' numérico");

        return p;
    }

    // ---------- Auxiliares ----------

    private static JsonElement Casos()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(RutaCasos));
        return doc.RootElement.GetProperty("casos").Clone();
    }

    private static JsonElement BuscarCaso(string id)
    {
        var encontrados = Casos().EnumerateArray().Where(c => Texto(c, "id", "") == id).ToList();
        Assert.True(encontrados.Count == 1, $"El caso '{id}' aparece {encontrados.Count} veces en casos.json.");
        return encontrados[0];
    }

    private static string Texto(JsonElement e, string campo, string porDefecto) =>
        e.TryGetProperty(campo, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()!.Trim() : porDefecto;

    private static decimal? DecimalONulo(JsonElement e) => e.ValueKind == JsonValueKind.Null ? null : e.GetDecimal();

    private static string Mostrar(decimal? d) => d?.ToString(CultureInfo.InvariantCulture) ?? "null";
}
