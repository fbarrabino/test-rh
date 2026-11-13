namespace TestRH.Domain.Gestion;

/// <summary>
/// Puesto de trabajo publicado por una empresa (esquema <c>gestion</c>, RF-02, RF-06).
/// Define el perfil requerido por dimensiones (<see cref="Dimensiones"/>) sin FK al esquema <c>psicometria</c> (ADR 0002).
/// </summary>
public sealed class Puesto
{
    private readonly List<PuestoDimension> dimensiones = [];

    private Puesto() { }

    public Guid Id { get; private set; }
    public Guid EmpresaId { get; private set; }
    public string Titulo { get; private set; } = "";
    public string Descripcion { get; private set; } = "";
    public bool Activo { get; private set; }

    public IReadOnlyList<PuestoDimension> Dimensiones => dimensiones;

    public static Puesto Crear(
        Guid empresaId,
        string titulo,
        string descripcion,
        Guid? id = null)
    {
        if (empresaId == Guid.Empty)
            throw new ArgumentException("La empresa es obligatoria.", nameof(empresaId));
        if (string.IsNullOrWhiteSpace(titulo))
            throw new ArgumentException("El título del puesto es obligatorio.", nameof(titulo));
        if (string.IsNullOrWhiteSpace(descripcion))
            throw new ArgumentException("La descripción del puesto es obligatoria.", nameof(descripcion));

        return new Puesto
        {
            Id = id ?? Guid.NewGuid(),
            EmpresaId = empresaId,
            Titulo = titulo.Trim(),
            Descripcion = descripcion.Trim(),
            Activo = true,
        };
    }

    public void Actualizar(string titulo, string descripcion)
    {
        if (string.IsNullOrWhiteSpace(titulo))
            throw new ArgumentException("El título del puesto es obligatorio.", nameof(titulo));
        if (string.IsNullOrWhiteSpace(descripcion))
            throw new ArgumentException("La descripción del puesto es obligatoria.", nameof(descripcion));

        Titulo = titulo.Trim();
        Descripcion = descripcion.Trim();
    }

    public void CambiarEstado(bool activo) => Activo = activo;

    public void ReemplazarPerfil(IEnumerable<(string InstrumentoCodigo, string DimensionCodigo, decimal ValorMin, decimal ValorMax)> nuevasDimensiones)
    {
        ArgumentNullException.ThrowIfNull(nuevasDimensiones);

        var lista = new List<PuestoDimension>();
        var claves = new HashSet<(string, string)>();

        foreach (var (inst, dim, min, max) in nuevasDimensiones)
        {
            var pd = PuestoDimension.Crear(Id, inst, dim, min, max);
            if (!claves.Add((pd.InstrumentoCodigo, pd.DimensionCodigo)))
                throw new ArgumentException($"La dimensión '{pd.DimensionCodigo}' del instrumento '{pd.InstrumentoCodigo}' está repetida en el perfil.");
            lista.Add(pd);
        }

        dimensiones.Clear();
        dimensiones.AddRange(lista);
    }
}

/// <summary>
/// Rango esperado de puntaje para una dimensión en un puesto (RF-02, RF-06, ADR 0002).
/// Se vincula por <see cref="InstrumentoCodigo"/> y <see cref="DimensionCodigo"/> para sobrevivir a nuevas versiones del instrumento.
/// </summary>
public sealed class PuestoDimension
{
    private PuestoDimension() { }

    public Guid PuestoId { get; private set; }
    public string InstrumentoCodigo { get; private set; } = "";
    public string DimensionCodigo { get; private set; } = "";
    public decimal ValorMin { get; private set; }
    public decimal ValorMax { get; private set; }

    public static PuestoDimension Crear(
        Guid puestoId,
        string instrumentoCodigo,
        string dimensionCodigo,
        decimal valorMin,
        decimal valorMax)
    {
        if (puestoId == Guid.Empty)
            throw new ArgumentException("El puesto es obligatorio.", nameof(puestoId));
        if (string.IsNullOrWhiteSpace(instrumentoCodigo))
            throw new ArgumentException("El código de instrumento es obligatorio.", nameof(instrumentoCodigo));
        if (string.IsNullOrWhiteSpace(dimensionCodigo))
            throw new ArgumentException("El código de dimensión es obligatorio.", nameof(dimensionCodigo));
        if (valorMin > valorMax)
            throw new ArgumentException($"El valor mínimo ({valorMin}) no puede superar al valor máximo ({valorMax}).");

        return new PuestoDimension
        {
            PuestoId = puestoId,
            InstrumentoCodigo = instrumentoCodigo.Trim().ToUpperInvariant(),
            DimensionCodigo = dimensionCodigo.Trim().ToUpperInvariant(),
            ValorMin = valorMin,
            ValorMax = valorMax,
        };
    }
}
