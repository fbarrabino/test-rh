namespace TestRH.Infrastructure.IA;

/// <summary>Sección "IA" de la configuración (RNF-10). La clave va solo en user-secrets o variables de entorno.</summary>
public sealed class OpcionesIA
{
    public const string Seccion = "IA";
    public const string ProveedorGemini = "Gemini";
    public const string ProveedorFake = "Fake";

    /// <summary>Gemini o Fake. Gemini sin clave arranca con el Fake (ADR 0007).</summary>
    public string Proveedor { get; set; } = ProveedorFake;

    /// <summary>Tiempo máximo por generación, reintento incluido. Por debajo de los 30 s de RNF-03.</summary>
    public double TimeoutSegundos { get; set; } = 25;

    public OpcionesGemini Gemini { get; set; } = new();
}

public sealed class OpcionesGemini
{
    public string Endpoint { get; set; } = "https://generativelanguage.googleapis.com/v1beta";
    public string Modelo { get; set; } = "gemini-2.5-flash";
    public string ApiKey { get; set; } = "";
}
