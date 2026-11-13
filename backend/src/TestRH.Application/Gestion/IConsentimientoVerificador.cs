using TestRH.Domain.Gestion;

namespace TestRH.Application.Gestion;

/// <summary>
/// Contrato C-4 (GES-05): verifica si un candidato aceptó el tratamiento de datos personales
/// y el aviso previo de uso de IA sobre la versión vigente del texto legal (RNF-02).
/// </summary>
public interface IConsentimientoVerificador
{
    Task<bool> TieneConsentimientoVigenteAsync(Guid candidatoId, CancellationToken ct = default);
}

public sealed class ConsentimientoOptions
{
    public const string Seccion = "Consentimiento";

    public string VersionTexto { get; set; } = ConsentimientoInformado.VersionVigente;

    public string TextoTratamientoDatos { get; set; } =
        "Autorizo el tratamiento confidencial de mis datos personales y de las respuestas a los instrumentos psicológicos con fines exclusivos de evaluación laboral para los procesos en los que participo, pudiendo ejercer en cualquier momento mis derechos de acceso, rectificación y supresión.";

    public string TextoAvisoUsoIA { get; set; } =
        "Tomo conocimiento de que los puntajes numéricos obtenidos por dimensión serán procesados de forma estrictamente anonimizada (sin nombre, documento, correo ni teléfono) por un asistente de inteligencia artificial como apoyo descriptivo para el profesional reclutador, quien conserva siempre la decisión final.";
}

public sealed record EstadoConsentimientoDto(
    string VersionTexto,
    string TextoTratamientoDatos,
    string TextoAvisoUsoIA,
    bool Aceptado,
    DateTime? FechaAceptacion);

public sealed record RegistrarConsentimientoRequest(
    bool AceptaTratamientoDatos,
    bool AceptaUsoIA);
