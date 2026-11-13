namespace TestRH.Domain.Psicometria;

public static class EstadosEvaluacion
{
    public const string Asignada = "Asignada";
    public const string EnCurso = "EnCurso";
    public const string Completada = "Completada";
    public const string Corregida = "Corregida";
}

public sealed class TransicionEstadoInvalidaException(string estadoActual, string operacion)
    : InvalidOperationException($"La evaluación en estado '{estadoActual}' no admite la operación '{operacion}'.")
{
    public string EstadoActual { get; } = estadoActual;
    public string Operacion { get; } = operacion;
}

/// <summary>
/// Patrón State para el ciclo de vida de la evaluación (RF-04, RNF-06, EVA-04).
/// </summary>
public abstract class EstadoEvaluacion
{
    public abstract string Nombre { get; }

    public virtual EstadoEvaluacion Iniciar() =>
        throw new TransicionEstadoInvalidaException(Nombre, "Iniciar");

    public virtual void ValidarPuedeResponder() =>
        throw new TransicionEstadoInvalidaException(Nombre, "Responder");

    public virtual EstadoEvaluacion Enviar() =>
        throw new TransicionEstadoInvalidaException(Nombre, "Enviar");

    public virtual EstadoEvaluacion Corregir() =>
        throw new TransicionEstadoInvalidaException(Nombre, "Corregir");

    public static EstadoEvaluacion DesdeNombre(string estado) => estado switch
    {
        EstadosEvaluacion.Asignada => EstadoAsignada.Instancia,
        EstadosEvaluacion.EnCurso => EstadoEnCurso.Instancia,
        EstadosEvaluacion.Completada => EstadoCompletada.Instancia,
        EstadosEvaluacion.Corregida => EstadoCorregida.Instancia,
        _ => throw new ArgumentException($"Estado de evaluación desconocido: '{estado}'.", nameof(estado)),
    };
}

public sealed class EstadoAsignada : EstadoEvaluacion
{
    public static readonly EstadoAsignada Instancia = new();
    public override string Nombre => EstadosEvaluacion.Asignada;
    public override EstadoEvaluacion Iniciar() => EstadoEnCurso.Instancia;
}

public sealed class EstadoEnCurso : EstadoEvaluacion
{
    public static readonly EstadoEnCurso Instancia = new();
    public override string Nombre => EstadosEvaluacion.EnCurso;
    public override EstadoEvaluacion Iniciar() => this;
    public override void ValidarPuedeResponder() { }
    public override EstadoEvaluacion Enviar() => EstadoCompletada.Instancia;
}

public sealed class EstadoCompletada : EstadoEvaluacion
{
    public static readonly EstadoCompletada Instancia = new();
    public override string Nombre => EstadosEvaluacion.Completada;
    public override EstadoEvaluacion Corregir() => EstadoCorregida.Instancia;
}

public sealed class EstadoCorregida : EstadoEvaluacion
{
    public static readonly EstadoCorregida Instancia = new();
    public override string Nombre => EstadosEvaluacion.Corregida;
}

/// <summary>
/// Evaluación asignada a una postulación (RF-04, ADR 0001).
/// No contiene columnas de identificación personal.
/// </summary>
public class Evaluacion
{
    public Guid Id { get; private set; }
    public Guid PostulacionId { get; private set; }
    public Guid BateriaId { get; private set; }
    public string Estado { get; private set; } = EstadosEvaluacion.Asignada;
    public bool Autodesbloqueada { get; private set; }
    public DateTime FechaAsignacion { get; private set; }
    public DateTime? FechaInicio { get; private set; }
    public DateTime? FechaEnvio { get; private set; }
    public DateTime? FechaCorreccion { get; private set; }

    private readonly List<EvaluacionInstrumento> instrumentos = [];
    private readonly List<Respuesta> respuestas = [];
    private readonly List<Puntaje> puntajes = [];

    public IReadOnlyList<EvaluacionInstrumento> Instrumentos => instrumentos;
    public IReadOnlyList<Respuesta> Respuestas => respuestas;
    public IReadOnlyList<Puntaje> Puntajes => puntajes;

    private Evaluacion() { }

    public static Evaluacion Asignar(
        Guid postulacionId,
        Guid bateriaId,
        IReadOnlyCollection<(Guid InstrumentoId, int Orden)> versionesInstrumentos,
        DateTime fechaAsignacion,
        bool autodesbloqueada = false)
    {
        if (postulacionId == Guid.Empty) throw new ArgumentException("La postulación es obligatoria.", nameof(postulacionId));
        if (bateriaId == Guid.Empty) throw new ArgumentException("La batería es obligatoria.", nameof(bateriaId));
        if (versionesInstrumentos is null || versionesInstrumentos.Count == 0)
            throw new ArgumentException("La evaluación debe incluir al menos un instrumento.", nameof(versionesInstrumentos));

        var evaluacion = new Evaluacion
        {
            Id = Guid.NewGuid(),
            PostulacionId = postulacionId,
            BateriaId = bateriaId,
            Estado = EstadosEvaluacion.Asignada,
            Autodesbloqueada = autodesbloqueada,
            FechaAsignacion = fechaAsignacion,
        };

        foreach (var (instId, orden) in versionesInstrumentos.OrderBy(v => v.Orden))
        {
            evaluacion.instrumentos.Add(new EvaluacionInstrumento(evaluacion.Id, instId, orden));
        }

        return evaluacion;
    }

    public EstadoEvaluacion EstadoActual => EstadoEvaluacion.DesdeNombre(Estado);

    public void Iniciar(DateTime fechaHora)
    {
        var nuevo = EstadoActual.Iniciar();
        Estado = nuevo.Nombre;
        FechaInicio ??= fechaHora;
    }

    public Respuesta RegistrarRespuesta(Guid itemId, Guid? opcionRespuestaId, int latenciaMs, DateTime fechaHora)
    {
        EstadoActual.ValidarPuedeResponder();
        if (itemId == Guid.Empty) throw new ArgumentException("El ítem es obligatorio.", nameof(itemId));
        if (latenciaMs < 0 || latenciaMs > 3_600_000)
            throw new ArgumentException("La latencia de respuesta no es válida.", nameof(latenciaMs));

        var existente = respuestas.FirstOrDefault(r => r.ItemId == itemId);
        if (existente is not null)
        {
            existente.Actualizar(opcionRespuestaId, latenciaMs, fechaHora);
            return existente;
        }

        var nueva = Respuesta.Crear(Id, itemId, opcionRespuestaId, latenciaMs, fechaHora);
        respuestas.Add(nueva);
        return nueva;
    }

    public void MarcarCompletada(DateTime fechaEnvio)
    {
        var nuevo = EstadoActual.Enviar();
        Estado = nuevo.Nombre;
        FechaEnvio = fechaEnvio;
    }

    public void RegistrarCorreccion(IReadOnlyCollection<Puntaje> puntajesCalculados, DateTime fechaCorreccion)
    {
        ArgumentNullException.ThrowIfNull(puntajesCalculados);
        var nuevo = EstadoActual.Corregir();
        puntajes.Clear();
        puntajes.AddRange(puntajesCalculados);
        Estado = nuevo.Nombre;
        FechaCorreccion = fechaCorreccion;
    }
}

public class EvaluacionInstrumento
{
    public Guid EvaluacionId { get; private set; }
    public Guid InstrumentoId { get; private set; }
    public int Orden { get; private set; }

    private EvaluacionInstrumento() { }

    public EvaluacionInstrumento(Guid evaluacionId, Guid instrumentoId, int orden)
    {
        EvaluacionId = evaluacionId;
        InstrumentoId = instrumentoId;
        Orden = orden;
    }
}

public class Respuesta
{
    public Guid Id { get; private set; }
    public Guid EvaluacionId { get; private set; }
    public Guid ItemId { get; private set; }
    public Guid? OpcionRespuestaId { get; private set; }
    public int LatenciaMs { get; private set; }
    public DateTime FechaHora { get; private set; }
    public DateTime? FechaModificacion { get; private set; }

    private Respuesta() { }

    public static Respuesta Crear(Guid evaluacionId, Guid itemId, Guid? opcionRespuestaId, int latenciaMs, DateTime fechaHora) =>
        new()
        {
            Id = Guid.NewGuid(),
            EvaluacionId = evaluacionId,
            ItemId = itemId,
            OpcionRespuestaId = opcionRespuestaId,
            LatenciaMs = latenciaMs,
            FechaHora = fechaHora,
        };

    public void Actualizar(Guid? opcionRespuestaId, int latenciaMs, DateTime fechaModificacion)
    {
        OpcionRespuestaId = opcionRespuestaId;
        LatenciaMs = latenciaMs;
        FechaModificacion = fechaModificacion;
    }
}

public static class NivelesPuntaje
{
    public const string Item = "Item";
    public const string Dimension = "Dimension";
    public const string Total = "Total";
}

public class Puntaje
{
    public Guid Id { get; private set; }
    public Guid EvaluacionId { get; private set; }
    public Guid InstrumentoId { get; private set; }
    public string Nivel { get; private set; } = string.Empty;
    public Guid? ItemId { get; private set; }
    public Guid? DimensionId { get; private set; }
    public decimal ValorBruto { get; private set; }
    public decimal? Percentil { get; private set; }
    public DateTime FechaCalculo { get; private set; }

    private Puntaje() { }

    public static Puntaje DeItem(Guid evaluacionId, Guid instrumentoId, Guid itemId, decimal valorBruto, DateTime fechaCalculo) =>
        new()
        {
            Id = Guid.NewGuid(),
            EvaluacionId = evaluacionId,
            InstrumentoId = instrumentoId,
            Nivel = NivelesPuntaje.Item,
            ItemId = itemId,
            ValorBruto = valorBruto,
            FechaCalculo = fechaCalculo,
        };

    public static Puntaje DeDimension(Guid evaluacionId, Guid instrumentoId, Guid dimensionId, decimal valorBruto, decimal? percentil, DateTime fechaCalculo) =>
        new()
        {
            Id = Guid.NewGuid(),
            EvaluacionId = evaluacionId,
            InstrumentoId = instrumentoId,
            Nivel = NivelesPuntaje.Dimension,
            DimensionId = dimensionId,
            ValorBruto = valorBruto,
            Percentil = percentil,
            FechaCalculo = fechaCalculo,
        };

    public static Puntaje Total(Guid evaluacionId, Guid instrumentoId, decimal valorBruto, DateTime fechaCalculo) =>
        new()
        {
            Id = Guid.NewGuid(),
            EvaluacionId = evaluacionId,
            InstrumentoId = instrumentoId,
            Nivel = NivelesPuntaje.Total,
            ValorBruto = valorBruto,
            FechaCalculo = fechaCalculo,
        };
}
