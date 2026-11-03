using System.Text.RegularExpressions;
using TestRH.Application.Auditoria;

namespace TestRH.Application.IA;

/// <summary>
/// Decorator de anonimización (RF-08, ADR 0007): todo envío al proveedor pasa por acá.
/// Valida la variante de la solicitud, escanea cada texto y, ante cualquier hallazgo, falla cerrado:
/// registra el intento en auditoría sin el dato detectado y no llama al proveedor.
/// </summary>
public sealed partial class ClienteIAAnonimizador(IClienteIA proveedor, IAuditoriaRegistro auditoria) : IClienteIA
{
    public const string AccionBloqueo = "EnvioIABloqueado";
    public const string EntidadSolicitud = "SolicitudIA";

    public async Task<RespuestaClienteIA> GenerarAsync(SolicitudAnonimaIA solicitud, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(solicitud);

        var motivo = MotivoDeBloqueo(solicitud);
        if (motivo is not null)
        {
            var intentoId = Guid.NewGuid();
            await auditoria.RegistrarAsync(AccionBloqueo, EntidadSolicitud, intentoId, motivo, ct);
            throw new EnvioIABloqueadoException(intentoId, motivo);
        }

        return await proveedor.GenerarAsync(solicitud, ct);
    }

    /// <summary>Devuelve el motivo (detector y campo, nunca el valor) o null si la solicitud puede salir.</summary>
    private static string? MotivoDeBloqueo(SolicitudAnonimaIA solicitud)
    {
        if (Detectar(solicitud.Instrucciones, buscarNombrePropio: true) is { } enInstrucciones)
            return Motivo(enInstrucciones, nameof(SolicitudAnonimaIA.Instrucciones));

        for (var i = 0; i < solicitud.Dimensiones.Count; i++)
        {
            var d = solicitud.Dimensiones[i];
            var campos = new (string Nombre, string? Valor)[]
            {
                (nameof(d.Codigo), d.Codigo), (nameof(d.Nombre), d.Nombre),
                (nameof(d.Descriptor), d.Descriptor), (nameof(d.Estado), d.Estado),
            };
            foreach (var (campo, valor) in campos)
                if (Detectar(valor, buscarNombrePropio: false) is { } detector)
                    return Motivo(detector, $"Dimensiones[{i}].{campo}");

            if (solicitud.Tipo == TipoSalidaIA.ReporteDevolutivo
                && (d.RequeridoMinimo is not null || d.RequeridoMaximo is not null || d.Estado is not null))
                return Motivo("DatoDelPuestoEnReporte", $"Dimensiones[{i}]");
        }

        for (var i = 0; i < solicitud.MarcasValidez.Count; i++)
            if (Detectar(solicitud.MarcasValidez[i].Detector, buscarNombrePropio: false) is { } detector)
                return Motivo(detector, $"MarcasValidez[{i}].Detector");

        if (solicitud.Tipo == TipoSalidaIA.ReporteDevolutivo && solicitud.MarcasValidez.Count > 0)
            return Motivo("ValidezEnReporte", nameof(SolicitudAnonimaIA.MarcasValidez));

        return null;
    }

    private static string? Detectar(string? texto, bool buscarNombrePropio)
    {
        if (string.IsNullOrEmpty(texto)) return null;
        if (Correo().IsMatch(texto)) return "Correo";
        if (SecuenciaNumerica().IsMatch(texto)) return "SecuenciaNumerica";
        if (buscarNombrePropio && NombrePropio().IsMatch(texto)) return "NombrePropio";
        return null;
    }

    private static string Motivo(string detector, string campo) => $"Detector={detector}; Campo={campo}";

    [GeneratedRegex(@"[\w.%+-]+@[\w-]+(\.[\w-]+)+")]
    private static partial Regex Correo();

    /// <summary>7 o más dígitos, con o sin separadores: documento, teléfono, fecha.</summary>
    [GeneratedRegex(@"\d(?:[\s.\-()]*\d){6,}")]
    private static partial Regex SecuenciaNumerica();

    /// <summary>Dos o más palabras capitalizadas seguidas.</summary>
    [GeneratedRegex(@"\b\p{Lu}\p{Ll}+(?:\s+\p{Lu}\p{Ll}+)+\b")]
    private static partial Regex NombrePropio();
}
