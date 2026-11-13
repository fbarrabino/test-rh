namespace TestRH.Domain.Psicometria;

/// <summary>
/// Resultado de un detector de validez sobre una evaluación (RF-07, diccionario de psicometría).
/// Marca el protocolo para revisión profesional: nunca lo invalida ni emite un veredicto.
/// No contiene datos de identificación personal (ADR 0001).
/// </summary>
public class ResultadoValidez
{
    public const int LargoMaximoDetector = 60;
    public const int LargoMaximoDetalle = 500;

    public Guid Id { get; private set; }
    public Guid EvaluacionId { get; private set; }
    public string Detector { get; private set; } = string.Empty;
    public decimal Valor { get; private set; }
    public decimal Umbral { get; private set; }
    public bool Marcado { get; private set; }
    public string Detalle { get; private set; } = string.Empty;

    private ResultadoValidez() { }

    public static ResultadoValidez Crear(
        Guid evaluacionId,
        string detector,
        decimal valor,
        decimal umbral,
        bool marcado,
        string detalle,
        Guid? id = null)
    {
        if (evaluacionId == Guid.Empty) throw new ArgumentException("La evaluación es obligatoria.", nameof(evaluacionId));
        if (string.IsNullOrWhiteSpace(detector)) throw new ArgumentException("El detector es obligatorio.", nameof(detector));
        if (string.IsNullOrWhiteSpace(detalle)) throw new ArgumentException("El detalle es obligatorio.", nameof(detalle));

        var codigo = detector.Trim().ToUpperInvariant();
        if (codigo.Length > LargoMaximoDetector)
            throw new ArgumentException($"El código del detector supera los {LargoMaximoDetector} caracteres.", nameof(detector));

        // El detalle es informativo: se recorta en lugar de impedir el envío definitivo.
        var texto = detalle.Trim();
        if (texto.Length > LargoMaximoDetalle) texto = texto[..LargoMaximoDetalle];

        return new ResultadoValidez
        {
            Id = id ?? Guid.NewGuid(),
            EvaluacionId = evaluacionId,
            Detector = codigo,
            Valor = valor,
            Umbral = umbral,
            Marcado = marcado,
            Detalle = texto,
        };
    }
}
