namespace TestRH.Domain.Psicometria;

/// <summary>
/// Instrumento de evaluación psicológica versionado (RF-03, ADR 0002, ADR 0003).
/// Esquema psicometria: nunca contiene datos de identificación personal (ADR 0001).
/// </summary>
public class Instrumento
{
    public Guid Id { get; private set; }
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public int Version { get; private set; }
    public string TipoCorreccion { get; private set; } = string.Empty;
    public bool Activo { get; private set; }

    private readonly List<Dimension> dimensiones = [];
    private readonly List<Item> items = [];
    private readonly List<UmbralValidez> umbrales = [];

    public IReadOnlyList<Dimension> Dimensiones => dimensiones;
    public IReadOnlyList<Item> Items => items;
    public IReadOnlyList<UmbralValidez> Umbrales => umbrales;

    private Instrumento() { }

    public static Instrumento Crear(
        string codigo,
        string nombre,
        int version,
        string tipoCorreccion,
        bool activo = true,
        Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(codigo)) throw new ArgumentException("El código del instrumento es obligatorio.", nameof(codigo));
        if (string.IsNullOrWhiteSpace(nombre)) throw new ArgumentException("El nombre del instrumento es obligatorio.", nameof(nombre));
        if (version < 1) throw new ArgumentException("La versión debe ser mayor o igual a 1.", nameof(version));
        if (string.IsNullOrWhiteSpace(tipoCorreccion)) throw new ArgumentException("El tipo de corrección es obligatorio.", nameof(tipoCorreccion));
        if (!TiposCorreccion.EsValido(tipoCorreccion))
            throw new ArgumentException($"El tipo de corrección '{tipoCorreccion}' no está soportado.", nameof(tipoCorreccion));

        return new Instrumento
        {
            Id = id ?? Guid.NewGuid(),
            Codigo = codigo.Trim().ToUpperInvariant(),
            Nombre = nombre.Trim(),
            Version = version,
            TipoCorreccion = TiposCorreccion.Normalizar(tipoCorreccion),
            Activo = activo,
        };
    }

    public void ActualizarDatos(string nombre, string tipoCorreccion, bool activo)
    {
        if (string.IsNullOrWhiteSpace(nombre)) throw new ArgumentException("El nombre del instrumento es obligatorio.", nameof(nombre));
        if (!TiposCorreccion.EsValido(tipoCorreccion))
            throw new ArgumentException($"El tipo de corrección '{tipoCorreccion}' no está soportado.", nameof(tipoCorreccion));

        Nombre = nombre.Trim();
        TipoCorreccion = TiposCorreccion.Normalizar(tipoCorreccion);
        Activo = activo;
    }

    public void CambiarEstado(bool activo) => Activo = activo;

    public Dimension AgregarDimension(string codigo, string nombre, Guid? id = null)
    {
        var codNorm = codigo?.Trim().ToUpperInvariant() ?? "";
        if (dimensiones.Any(d => d.Codigo == codNorm))
            throw new InvalidOperationException($"Ya existe la dimensión '{codNorm}' en el instrumento.");

        var dimension = Dimension.Crear(Id, codNorm, nombre, id);
        dimensiones.Add(dimension);
        return dimension;
    }

    public Item AgregarItem(int orden, string enunciado, bool esDeseabilidadSocial = false, Guid? id = null)
    {
        if (items.Any(i => i.Orden == orden))
            throw new InvalidOperationException($"Ya existe un ítem con orden {orden} en el instrumento.");

        var item = Item.Crear(Id, orden, enunciado, esDeseabilidadSocial, id);
        items.Add(item);
        return item;
    }

    public UmbralValidez AgregarUmbral(string tipo, decimal valor, Guid? id = null)
    {
        var umbral = UmbralValidez.Crear(Id, tipo, valor, id);
        umbrales.Add(umbral);
        return umbral;
    }

    public void LimpiarEstructura()
    {
        dimensiones.Clear();
        items.Clear();
        umbrales.Clear();
    }
}

public class Dimension
{
    public Guid Id { get; private set; }
    public Guid InstrumentoId { get; private set; }
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;

    private readonly List<Baremo> baremos = [];
    public IReadOnlyList<Baremo> Baremos => baremos;

    private Dimension() { }

    public static Dimension Crear(Guid instrumentoId, string codigo, string nombre, Guid? id = null)
    {
        if (instrumentoId == Guid.Empty) throw new ArgumentException("El instrumento es obligatorio.", nameof(instrumentoId));
        if (string.IsNullOrWhiteSpace(codigo)) throw new ArgumentException("El código de la dimensión es obligatorio.", nameof(codigo));
        if (string.IsNullOrWhiteSpace(nombre)) throw new ArgumentException("El nombre de la dimensión es obligatorio.", nameof(nombre));

        return new Dimension
        {
            Id = id ?? Guid.NewGuid(),
            InstrumentoId = instrumentoId,
            Codigo = codigo.Trim().ToUpperInvariant(),
            Nombre = nombre.Trim(),
        };
    }

    public Baremo AgregarBaremo(decimal puntajeDesde, decimal puntajeHasta, decimal percentil, string descriptor, Guid? id = null)
    {
        var nuevo = Baremo.Crear(Id, puntajeDesde, puntajeHasta, percentil, descriptor, id);
        baremos.Add(nuevo);
        ValidarTramosBaremo(baremos);
        return nuevo;
    }

    public static void ValidarTramosBaremo(IReadOnlyCollection<Baremo> tramos)
    {
        if (tramos.Count <= 1) return;

        var ordenados = tramos.OrderBy(b => b.PuntajeDesde).ThenBy(b => b.PuntajeHasta).ToList();
        for (var i = 1; i < ordenados.Count; i++)
        {
            var anterior = ordenados[i - 1];
            var actual = ordenados[i];
            if (actual.PuntajeDesde <= anterior.PuntajeHasta)
                throw new InvalidOperationException($"Los tramos de baremo [{anterior.PuntajeDesde}..{anterior.PuntajeHasta}] y [{actual.PuntajeDesde}..{actual.PuntajeHasta}] se solapan.");
        }
    }
}

public class Item
{
    public Guid Id { get; private set; }
    public Guid InstrumentoId { get; private set; }
    public int Orden { get; private set; }
    public string Enunciado { get; private set; } = string.Empty;
    public bool EsDeseabilidadSocial { get; private set; }

    private readonly List<OpcionRespuesta> opciones = [];
    private readonly List<ClaveCorreccion> claves = [];

    public IReadOnlyList<OpcionRespuesta> Opciones => opciones;
    public IReadOnlyList<ClaveCorreccion> Claves => claves;

    private Item() { }

    public static Item Crear(Guid instrumentoId, int orden, string enunciado, bool esDeseabilidadSocial = false, Guid? id = null)
    {
        if (instrumentoId == Guid.Empty) throw new ArgumentException("El instrumento es obligatorio.", nameof(instrumentoId));
        if (orden < 1) throw new ArgumentException("El orden del ítem debe ser mayor o igual a 1.", nameof(orden));
        if (string.IsNullOrWhiteSpace(enunciado)) throw new ArgumentException("El enunciado del ítem es obligatorio.", nameof(enunciado));

        return new Item
        {
            Id = id ?? Guid.NewGuid(),
            InstrumentoId = instrumentoId,
            Orden = orden,
            Enunciado = enunciado.Trim(),
            EsDeseabilidadSocial = esDeseabilidadSocial,
        };
    }

    public OpcionRespuesta AgregarOpcion(int orden, string texto, decimal valor, Guid? id = null)
    {
        if (opciones.Any(o => o.Orden == orden))
            throw new InvalidOperationException($"El ítem {Orden} ya tiene una opción con orden {orden}.");

        var opcion = OpcionRespuesta.Crear(Id, orden, texto, valor, id);
        opciones.Add(opcion);
        return opcion;
    }

    public ClaveCorreccion AgregarClave(Guid dimensionId, decimal peso = 1m, bool invertido = false, Guid? id = null)
    {
        var clave = ClaveCorreccion.Crear(Id, dimensionId, peso, invertido, id);
        claves.Add(clave);
        return clave;
    }
}

public class OpcionRespuesta
{
    public Guid Id { get; private set; }
    public Guid ItemId { get; private set; }
    public int Orden { get; private set; }
    public string Texto { get; private set; } = string.Empty;
    public decimal Valor { get; private set; }

    private OpcionRespuesta() { }

    public static OpcionRespuesta Crear(Guid itemId, int orden, string texto, decimal valor, Guid? id = null)
    {
        if (itemId == Guid.Empty) throw new ArgumentException("El ítem es obligatorio.", nameof(itemId));
        if (orden < 1) throw new ArgumentException("El orden de la opción debe ser mayor o igual a 1.", nameof(orden));
        if (string.IsNullOrWhiteSpace(texto)) throw new ArgumentException("El texto de la opción es obligatorio.", nameof(texto));

        return new OpcionRespuesta
        {
            Id = id ?? Guid.NewGuid(),
            ItemId = itemId,
            Orden = orden,
            Texto = texto.Trim(),
            Valor = valor,
        };
    }
}

public class ClaveCorreccion
{
    public Guid Id { get; private set; }
    public Guid ItemId { get; private set; }
    public Guid DimensionId { get; private set; }
    public decimal Peso { get; private set; }
    public bool Invertido { get; private set; }

    private ClaveCorreccion() { }

    public static ClaveCorreccion Crear(Guid itemId, Guid dimensionId, decimal peso = 1m, bool invertido = false, Guid? id = null)
    {
        if (itemId == Guid.Empty) throw new ArgumentException("El ítem es obligatorio.", nameof(itemId));
        if (dimensionId == Guid.Empty) throw new ArgumentException("La dimensión es obligatoria.", nameof(dimensionId));
        if (peso <= 0m) throw new ArgumentException("El peso de la clave debe ser mayor que cero.", nameof(peso));

        return new ClaveCorreccion
        {
            Id = id ?? Guid.NewGuid(),
            ItemId = itemId,
            DimensionId = dimensionId,
            Peso = peso,
            Invertido = invertido,
        };
    }
}

public class Baremo
{
    public Guid Id { get; private set; }
    public Guid DimensionId { get; private set; }
    public decimal PuntajeDesde { get; private set; }
    public decimal PuntajeHasta { get; private set; }
    public decimal Percentil { get; private set; }
    public string Descriptor { get; private set; } = string.Empty;

    private Baremo() { }

    public static Baremo Crear(Guid dimensionId, decimal puntajeDesde, decimal puntajeHasta, decimal percentil, string descriptor, Guid? id = null)
    {
        if (dimensionId == Guid.Empty) throw new ArgumentException("La dimensión es obligatoria.", nameof(dimensionId));
        if (puntajeDesde > puntajeHasta) throw new ArgumentException("El puntaje inicial del baremo no puede superar al final.");
        if (percentil is < 0m or > 100m) throw new ArgumentException("El percentil debe estar entre 0 y 100.", nameof(percentil));
        if (string.IsNullOrWhiteSpace(descriptor)) throw new ArgumentException("El descriptor del baremo es obligatorio.", nameof(descriptor));

        return new Baremo
        {
            Id = id ?? Guid.NewGuid(),
            DimensionId = dimensionId,
            PuntajeDesde = puntajeDesde,
            PuntajeHasta = puntajeHasta,
            Percentil = percentil,
            Descriptor = descriptor.Trim(),
        };
    }
}

public class UmbralValidez
{
    public Guid Id { get; private set; }
    public Guid InstrumentoId { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public decimal Valor { get; private set; }

    private UmbralValidez() { }

    public static UmbralValidez Crear(Guid instrumentoId, string tipo, decimal valor, Guid? id = null)
    {
        if (instrumentoId == Guid.Empty) throw new ArgumentException("El instrumento es obligatorio.", nameof(instrumentoId));
        if (string.IsNullOrWhiteSpace(tipo)) throw new ArgumentException("El tipo de umbral es obligatorio.", nameof(tipo));

        return new UmbralValidez
        {
            Id = id ?? Guid.NewGuid(),
            InstrumentoId = instrumentoId,
            Tipo = tipo.Trim().ToUpperInvariant(),
            Valor = valor,
        };
    }
}

public class Bateria
{
    public static readonly Guid PuestoGeneralId = Guid.Parse("8b2d5f0e-2a4b-4c8e-9f10-000000000100");

    public Guid Id { get; private set; }
    public Guid PuestoId { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public bool Activa { get; private set; }

    private readonly List<BateriaInstrumento> instrumentos = [];
    public IReadOnlyList<BateriaInstrumento> Instrumentos => instrumentos;

    private Bateria() { }

    public static Bateria Crear(string nombre, Guid? puestoId = null, bool activa = true, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(nombre)) throw new ArgumentException("El nombre de la batería es obligatorio.", nameof(nombre));

        return new Bateria
        {
            Id = id ?? Guid.NewGuid(),
            PuestoId = puestoId is null || puestoId == Guid.Empty ? PuestoGeneralId : puestoId.Value,
            Nombre = nombre.Trim(),
            Activa = activa,
        };
    }

    public void AgregarInstrumento(Instrumento instrumento, int orden)
    {
        ArgumentNullException.ThrowIfNull(instrumento);
        if (!instrumento.Activo)
            throw new InvalidOperationException($"El instrumento '{instrumento.Nombre}' está inactivo y no puede sumarse a una batería.");
        if (orden < 1)
            throw new ArgumentException("El orden debe ser mayor o igual a 1.", nameof(orden));
        if (instrumentos.Any(i => i.InstrumentoId == instrumento.Id))
            throw new InvalidOperationException("El instrumento ya forma parte de la batería.");
        if (instrumentos.Any(i => i.Orden == orden))
            throw new InvalidOperationException($"Ya hay un instrumento en el orden {orden} de la batería.");

        instrumentos.Add(new BateriaInstrumento(Id, instrumento.Id, orden));
    }

    public void CambiarEstado(bool activa) => Activa = activa;

    public void Renombrar(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) throw new ArgumentException("El nombre de la batería es obligatorio.", nameof(nombre));
        Nombre = nombre.Trim();
    }

    /// <summary>
    /// Reemplaza los instrumentos y su orden (EVA-01). Valida todo antes de cambiar nada: solo instrumentos activos,
    /// sin repetir instrumento ni orden. Conserva las filas de los instrumentos que siguen (solo cambia su orden).
    /// Las evaluaciones ya asignadas no se ven afectadas: guardan su propia copia de instrumentos y versiones.
    /// </summary>
    public void ReemplazarInstrumentos(IReadOnlyCollection<(Instrumento Instrumento, int Orden)> nuevos)
    {
        if (nuevos is null || nuevos.Count == 0)
            throw new ArgumentException("La batería debe incluir al menos un instrumento.", nameof(nuevos));

        var ids = new HashSet<Guid>();
        var ordenes = new HashSet<int>();
        foreach (var (instrumento, orden) in nuevos)
        {
            ArgumentNullException.ThrowIfNull(instrumento);
            if (!instrumento.Activo)
                throw new InvalidOperationException($"El instrumento '{instrumento.Nombre}' está inactivo y no puede sumarse a una batería.");
            if (orden < 1)
                throw new ArgumentException("El orden debe ser mayor o igual a 1.", nameof(nuevos));
            if (!ids.Add(instrumento.Id))
                throw new InvalidOperationException("El instrumento ya forma parte de la batería.");
            if (!ordenes.Add(orden))
                throw new InvalidOperationException($"Ya hay un instrumento en el orden {orden} de la batería.");
        }

        var ordenPorInstrumento = nuevos.ToDictionary(n => n.Instrumento.Id, n => n.Orden);
        instrumentos.RemoveAll(bi => !ordenPorInstrumento.ContainsKey(bi.InstrumentoId));
        foreach (var bi in instrumentos) bi.CambiarOrden(ordenPorInstrumento[bi.InstrumentoId]);
        foreach (var (instrumento, orden) in nuevos.Where(n => instrumentos.All(bi => bi.InstrumentoId != n.Instrumento.Id)))
            instrumentos.Add(new BateriaInstrumento(Id, instrumento.Id, orden));
    }
}

public class BateriaInstrumento
{
    public Guid BateriaId { get; private set; }
    public Guid InstrumentoId { get; private set; }
    public int Orden { get; private set; }

    private BateriaInstrumento() { }

    public BateriaInstrumento(Guid bateriaId, Guid instrumentoId, int orden)
    {
        BateriaId = bateriaId;
        InstrumentoId = instrumentoId;
        Orden = orden;
    }

    internal void CambiarOrden(int orden) => Orden = orden;
}
