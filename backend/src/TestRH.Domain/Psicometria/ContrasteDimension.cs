namespace TestRH.Domain.Psicometria;

/// <summary>Estados del contraste de una dimensión contra el rango requerido (RF-06, ADR 0006).</summary>
public static class EstadosContraste
{
    public const string Coincide = "Coincide";
    public const string Brecha = "Brecha";
    public const string AProfundizar = "AProfundizar";
}

/// <summary>
/// Regla determinística del contraste (RF-06). Se compara el percentil (0 a 100) con el rango requerido, límites incluidos:
/// dentro del rango = Coincide; por debajo del mínimo = Brecha; por encima del máximo = AProfundizar (excedente a indagar
/// en entrevista, REL-02 §3). Sin rango o sin percentil no hay estado. El sistema evidencia; no emite veredicto.
/// </summary>
public static class ContrasteDimension
{
    public static string? Calcular(decimal? percentil, decimal? requeridoMinimo, decimal? requeridoMaximo)
    {
        if (percentil is null || requeridoMinimo is null || requeridoMaximo is null) return null;
        if (percentil < requeridoMinimo) return EstadosContraste.Brecha;
        if (percentil > requeridoMaximo) return EstadosContraste.AProfundizar;
        return EstadosContraste.Coincide;
    }
}
