using System.Net;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Microsoft.Extensions.Options;
using TestRH.Application.IA;

namespace TestRH.Infrastructure.IA;

/// <summary>
/// Adapter hacia la API REST de Gemini (generateContent con salida estructurada). Solo se construye adentro de
/// <see cref="ClienteIAAnonimizador"/>. Reintenta una vez ante 5xx o conexión rechazada; 429, 4xx y tiempo agotado no se reintentan.
/// </summary>
internal sealed class ClienteIAGemini(IHttpClientFactory fabrica, IOptions<OpcionesIA> opciones) : IClienteIA
{
    public const string NombreHttpClient = "Gemini";
    private const int MaxIntentos = 2;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };

    public async Task<RespuestaClienteIA> GenerarAsync(SolicitudAnonimaIA solicitud, CancellationToken ct = default)
    {
        var op = opciones.Value;
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(TimeSpan.FromSeconds(op.TimeoutSegundos));
        var cliente = fabrica.CreateClient(NombreHttpClient);
        var url = $"{op.Gemini.Endpoint.TrimEnd('/')}/models/{op.Gemini.Modelo}:generateContent";

        for (var intento = 1; ; intento++)
        {
            using var pedido = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(Cuerpo(solicitud), options: Json) };
            pedido.Headers.Add("x-goog-api-key", op.Gemini.ApiKey);
            HttpResponseMessage respuesta;
            try
            {
                respuesta = await cliente.SendAsync(pedido, limite.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new FalloProveedorIAException(ResultadosSolicitudIA.Timeout, "El proveedor de IA no respondió a tiempo.");
            }
            catch (HttpRequestException) when (intento < MaxIntentos)
            {
                continue;
            }
            catch (HttpRequestException)
            {
                throw new FalloProveedorIAException(ResultadosSolicitudIA.ProveedorNoDisponible, "No se pudo conectar con el proveedor de IA.");
            }

            using (respuesta)
            {
                var status = (int)respuesta.StatusCode;
                if (status >= 500 && intento < MaxIntentos) continue;
                if (status >= 500 || respuesta.StatusCode == HttpStatusCode.TooManyRequests)
                    throw new FalloProveedorIAException(ResultadosSolicitudIA.ProveedorNoDisponible, $"El proveedor de IA respondió {status}.");
                if (!respuesta.IsSuccessStatusCode)
                    throw new FalloProveedorIAException(ResultadosSolicitudIA.Error, $"El proveedor de IA rechazó el pedido ({status}).");

                return Leer(await respuesta.Content.ReadAsStringAsync(limite.Token), op.Gemini.Modelo);
            }
        }
    }

    private static object Cuerpo(SolicitudAnonimaIA s) => new
    {
        systemInstruction = new { parts = new[] { new { text = s.Instrucciones } } },
        contents = new[]
        {
            new { role = "user", parts = new[] { new { text = JsonSerializer.Serialize(new { s.Dimensiones, s.MarcasValidez }, Json) } } },
        },
        generationConfig = new { responseMimeType = "application/json", responseSchema = s.Tipo == TipoSalidaIA.InformePerfil ? EsquemaInforme : EsquemaReporte },
    };

    private static RespuestaClienteIA Leer(string cuerpo, string modeloConfigurado)
    {
        try
        {
            using var json = JsonDocument.Parse(cuerpo);
            var raiz = json.RootElement;
            var texto = raiz.TryGetProperty("candidates", out var candidatos) && candidatos.GetArrayLength() > 0
                && candidatos[0].TryGetProperty("content", out var contenido)
                && contenido.TryGetProperty("parts", out var partes) && partes.GetArrayLength() > 0
                    ? partes[0].GetProperty("text").GetString()
                    : null;
            if (string.IsNullOrWhiteSpace(texto))
                throw new FalloProveedorIAException(ResultadosSolicitudIA.Error, "El proveedor de IA no devolvió texto.");

            var version = raiz.TryGetProperty("modelVersion", out var v) ? v.GetString() : null;
            return new RespuestaClienteIA(texto, version ?? modeloConfigurado);
        }
        catch (JsonException)
        {
            throw new FalloProveedorIAException(ResultadosSolicitudIA.Error, "La respuesta del proveedor de IA no es JSON.");
        }
    }

    private static readonly object Lista = new { type = "ARRAY", items = new { type = "STRING" } };

    /// <summary>Forma de ContenidoInformeIA + guía de entrevista (contrato C-7).</summary>
    private static readonly object EsquemaInforme = new
    {
        type = "OBJECT",
        properties = new
        {
            resumen = new { type = "STRING" },
            dimensiones = new
            {
                type = "ARRAY",
                items = new
                {
                    type = "OBJECT",
                    properties = new { codigo = new { type = "STRING" }, nombre = new { type = "STRING" }, descripcion = new { type = "STRING" } },
                    required = new[] { "codigo", "nombre", "descripcion" },
                },
            },
            coincidencias = Lista,
            brechas = Lista,
            aspectosAProfundizar = Lista,
            guiaEntrevista = Lista,
        },
        required = new[] { "resumen", "dimensiones", "coincidencias", "brechas", "aspectosAProfundizar", "guiaEntrevista" },
    };

    /// <summary>Forma de ContenidoReporteIA (contrato C-7).</summary>
    private static readonly object EsquemaReporte = new
    {
        type = "OBJECT",
        properties = new { fortalezas = Lista, estiloDeTrabajo = new { type = "STRING" }, rolesAfines = Lista },
        required = new[] { "fortalezas", "estiloDeTrabajo", "rolesAfines" },
    };
}
