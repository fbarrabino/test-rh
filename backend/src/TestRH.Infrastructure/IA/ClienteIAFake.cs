using System.Text.Json;
using TestRH.Application.IA;

namespace TestRH.Infrastructure.IA;

/// <summary>
/// Adapter determinístico, sin red ni clave: para desarrollo, tests y demo sin conexión (ADR 0007).
/// Arma el mismo JSON que pide el contrato C-7 a partir de los puntajes recibidos.
/// </summary>
internal sealed class ClienteIAFake : IClienteIA
{
    public const string ModeloVersion = "fake-determinista-1";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task<RespuestaClienteIA> GenerarAsync(SolicitudAnonimaIA solicitud, CancellationToken ct = default)
    {
        var dims = solicitud.Dimensiones;
        object cuerpo = solicitud.Tipo == TipoSalidaIA.InformePerfil
            ? new
            {
                resumen = $"Informe FICTICIO del adaptador Fake (sin IA) sobre {dims.Count} dimensiones.",
                dimensiones = dims.Select(d => new { codigo = d.Codigo, nombre = d.Nombre, descripcion = Descripcion(d) }),
                coincidencias = ConEstado(dims, "Coincide", "dentro del rango requerido"),
                brechas = ConEstado(dims, "Brecha", "fuera del rango requerido"),
                aspectosAProfundizar = ConEstado(dims, "AProfundizar", "a profundizar en la entrevista"),
                guiaEntrevista = dims.Select(d => $"¿Podés contar una situación reciente relacionada con {d.Nombre.ToLowerInvariant()}?"),
            }
            : new
            {
                fortalezas = dims.Select(d => $"{d.Nombre}: {Descripcion(d)}"),
                estiloDeTrabajo = "Texto FICTICIO del adaptador Fake (sin IA).",
                rolesAfines = Array.Empty<string>(),
            };

        return Task.FromResult(new RespuestaClienteIA(JsonSerializer.Serialize(cuerpo, Json), ModeloVersion));
    }

    private static string Descripcion(DimensionAnonimaIA d) =>
        $"Valor bruto {d.ValorBruto}, percentil {d.Percentil?.ToString() ?? "sin baremo"}, descriptor {d.Descriptor ?? "sin descriptor"}.";

    private static IEnumerable<string> ConEstado(IEnumerable<DimensionAnonimaIA> dims, string estado, string texto) =>
        dims.Where(d => d.Estado == estado).Select(d => $"{d.Nombre}: {texto}.");
}
