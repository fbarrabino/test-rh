using System.ComponentModel.DataAnnotations;

namespace TestRH.Application.Psicometria;

// ---------- Catálogo de Instrumentos y Baterías (EVA-01, C-8, C-12) ----------

public sealed record BaremoDto(
    decimal PuntajeDesde,
    decimal PuntajeHasta,
    decimal Percentil,
    string Descriptor);

public sealed record DimensionDto(
    Guid Id,
    string Codigo,
    string Nombre,
    IReadOnlyList<BaremoDto> Baremos);

public sealed record OpcionRespuestaDto(
    Guid Id,
    int Orden,
    string Texto,
    decimal Valor);

public sealed record ClaveCorreccionDto(
    string DimensionCodigo,
    decimal Peso,
    bool Invertido);

public sealed record ItemDto(
    Guid Id,
    int Orden,
    string Enunciado,
    bool EsDeseabilidadSocial,
    IReadOnlyList<OpcionRespuestaDto> Opciones,
    IReadOnlyList<ClaveCorreccionDto> Claves);

public sealed record UmbralValidezDto(
    string Tipo,
    decimal Valor);

public sealed record InstrumentoResumenDto(
    Guid Id,
    string Codigo,
    string Nombre,
    int Version,
    string TipoCorreccion,
    bool Activo,
    int CantidadDimensiones,
    int CantidadItems,
    bool UsadoEnEvaluaciones);

public sealed record InstrumentoDetalleDto(
    Guid Id,
    string Codigo,
    string Nombre,
    int Version,
    string TipoCorreccion,
    bool Activo,
    bool UsadoEnEvaluaciones,
    IReadOnlyList<DimensionDto> Dimensiones,
    IReadOnlyList<ItemDto> Items,
    IReadOnlyList<UmbralValidezDto> Umbrales);

public sealed record DimensionEntradaDto(
    [Required] string Codigo,
    [Required] string Nombre,
    IReadOnlyList<BaremoDto>? Baremos = null);

public sealed record OpcionEntradaDto(
    int Orden,
    [Required] string Texto,
    decimal Valor);

public sealed record ClaveEntradaDto(
    [Required] string DimensionCodigo,
    decimal Peso = 1m,
    bool Invertido = false);

public sealed record ItemEntradaDto(
    int Orden,
    [Required] string Enunciado,
    bool EsDeseabilidadSocial,
    [Required] IReadOnlyList<OpcionEntradaDto> Opciones,
    IReadOnlyList<ClaveEntradaDto>? Claves = null);

public sealed record GuardarInstrumentoRequest(
    [Required(ErrorMessage = "El código es obligatorio.")] string Codigo,
    [Required(ErrorMessage = "El nombre es obligatorio.")] string Nombre,
    [Required(ErrorMessage = "El tipo de corrección es obligatorio.")] string TipoCorreccion,
    bool Activo,
    [Required] IReadOnlyList<DimensionEntradaDto> Dimensiones,
    [Required] IReadOnlyList<ItemEntradaDto> Items,
    IReadOnlyList<UmbralValidezDto>? Umbrales = null);

// Contrato C-12: plantilla JSON de importación de instrumento.
public sealed record InstrumentoCabeceraJsonDto(
    string Codigo,
    string Nombre,
    string TipoCorreccion);

public sealed record DimensionJsonDto(
    string Codigo,
    string Nombre);

public sealed record OpcionJsonDto(
    int Orden,
    string Texto,
    decimal Valor);

public sealed record ItemJsonDto(
    int Orden,
    string Enunciado,
    bool EsDeseabilidadSocial,
    IReadOnlyList<OpcionJsonDto> Opciones);

public sealed record ClaveJsonDto(
    int ItemOrden,
    string DimensionCodigo,
    decimal Peso,
    bool Invertido);

public sealed record BaremoJsonDto(
    string DimensionCodigo,
    decimal PuntajeDesde,
    decimal PuntajeHasta,
    decimal Percentil,
    string Descriptor);

public sealed record ImportarInstrumentoRequest(
    string Origen,
    InstrumentoCabeceraJsonDto Instrumento,
    IReadOnlyList<DimensionJsonDto> Dimensiones,
    IReadOnlyList<ItemJsonDto> Items,
    IReadOnlyList<ClaveJsonDto>? Claves = null,
    IReadOnlyList<BaremoJsonDto>? Baremos = null,
    IReadOnlyList<UmbralValidezDto>? Umbrales = null);

// Contrato C-8: ICatalogoInstrumentos.
public sealed record DimensionCatalogoDto(string Codigo, string Nombre);

public sealed record InstrumentoCatalogoDto(
    Guid Id,
    string Codigo,
    string Nombre,
    int Version,
    IReadOnlyList<DimensionCatalogoDto> Dimensiones);

// Baterías
public sealed record BateriaInstrumentoItemDto(
    Guid InstrumentoId,
    string Codigo,
    string Nombre,
    int Version,
    int Orden);

public static class CodigosAccesoPsicometria
{
    public static string ParaBateria(Guid bateriaId) =>
        $"BAT-{bateriaId.ToString("N")[..6].ToUpperInvariant()}";
}

public sealed record BateriaDto(
    Guid Id,
    Guid PuestoId,
    string Nombre,
    bool Activa,
    IReadOnlyList<BateriaInstrumentoItemDto> Instrumentos,
    string CodigoAcceso = "");

public sealed record BateriaInstrumentoEntradaDto(Guid InstrumentoId, int Orden);

public sealed record CrearBateriaRequest(
    [Required(ErrorMessage = "El nombre de la batería es obligatorio.")] string Nombre,
    Guid? PuestoId,
    [Required] IReadOnlyList<BateriaInstrumentoEntradaDto> Instrumentos);

// EVA-01: edición de nombre e instrumentos (con su orden). El puesto no se edita (no hay Puesto todavía).
public sealed record EditarBateriaRequest(
    [Required(ErrorMessage = "El nombre de la batería es obligatorio.")] string Nombre,
    [Required] IReadOnlyList<BateriaInstrumentoEntradaDto> Instrumentos);

public sealed record CambiarEstadoBateriaRequest(bool Activa);

// ---------- Flujo de Rendición y Asignación (EVA-04, C-10) ----------

public sealed record CandidatoAsignableDto(
    Guid Id,
    Guid UsuarioId,
    string Nombre,
    string Apellido,
    string Email);

public sealed record AsignarEvaluacionRequest(
    Guid CandidatoId,
    Guid? BateriaId = null,
    Guid? InstrumentoId = null,
    Guid? PostulacionId = null);

public sealed record DesbloquearEvaluacionRequest(
    [Required(ErrorMessage = "Ingresá el código de acceso del cuestionario o batería.")] string Codigo);

public sealed record PuntajeDimensionResumenDto(
    Guid InstrumentoId,
    string InstrumentoNombre,
    string DimensionCodigo,
    string DimensionNombre,
    decimal ValorBruto,
    decimal? Percentil,
    string? Descriptor);

public sealed record EvaluacionResumenReclutadorDto(
    Guid Id,
    Guid PostulacionId,
    Guid CandidatoId,
    string CandidatoNombreCompleto,
    string CandidatoEmail,
    Guid BateriaId,
    string BateriaNombre,
    string Estado,
    int TotalItems,
    int ItemsRespondidos,
    DateTime FechaAsignacion,
    DateTime? FechaInicio,
    DateTime? FechaEnvio,
    DateTime? FechaCorreccion,
    decimal? PuntajeTotal,
    IReadOnlyList<PuntajeDimensionResumenDto> PuntajesDimension);

public sealed record EvaluacionCandidatoResumenDto(
    Guid Id,
    string Titulo,
    IReadOnlyList<string> Instrumentos,
    string Estado,
    int TotalItems,
    int ItemsRespondidos,
    DateTime FechaAsignacion,
    DateTime? FechaInicio,
    DateTime? FechaEnvio);

// Vista para rendir: NUNCA expone Valor, Claves ni Baremos al candidato.
public sealed record OpcionParaRendirDto(
    Guid Id,
    int Orden,
    string Texto);

public sealed record ItemParaRendirDto(
    Guid Id,
    Guid InstrumentoId,
    string InstrumentoNombre,
    int OrdenGlobal,
    int OrdenEnInstrumento,
    string Enunciado,
    IReadOnlyList<OpcionParaRendirDto> Opciones);

public sealed record RespuestaGuardadaDto(
    Guid ItemId,
    Guid? OpcionRespuestaId,
    int LatenciaMs);

public sealed record EvaluacionParaRendirDto(
    Guid Id,
    string Titulo,
    string Estado,
    bool ConsentimientoAceptado,
    string TextoConsentimiento,
    IReadOnlyList<ItemParaRendirDto> Items,
    IReadOnlyList<RespuestaGuardadaDto> Respuestas,
    Guid? SiguienteItemId);

public sealed record IniciarEvaluacionRequest(
    bool AceptaTratamientoDatos,
    bool AceptaUsoIA);

public sealed record GuardarRespuestaRequest(
    Guid ItemId,
    Guid OpcionRespuestaId,
    int LatenciaMs);

public sealed record ResultadoOperacion<T>(T? Valor, IReadOnlyList<string> Errores)
{
    public bool Exito => Valor is not null && Errores.Count == 0;
    public static ResultadoOperacion<T> Ok(T valor) => new(valor, []);
    public static ResultadoOperacion<T> Fallo(params string[] errores) => new(default, errores);
    public static ResultadoOperacion<T> Fallo(IReadOnlyList<string> errores) => new(default, errores);
}

// ---------- Validez (EVA-05, RF-07): solo Reclutador y Administrador. NUNCA se expone al candidato. ----------

public sealed record ResultadoValidezDto(
    string Detector,
    decimal Valor,
    decimal Umbral,
    bool Marcado,
    string Detalle);

public sealed record ValidezEvaluacionDto(
    Guid EvaluacionId,
    string Estado,
    bool TieneMarcasValidez,
    string Aviso,
    IReadOnlyList<ResultadoValidezDto> Resultados);

// Contrato C-10: IEstadoEvaluacionLectura
public sealed record EstadoEvaluacionPostulacionDto(
    Guid EvaluacionId,
    Guid PostulacionId,
    string Estado,
    DateTime FechaAsignacion,
    DateTime? FechaInicio,
    DateTime? FechaEnvio,
    DateTime? FechaCorreccion,
    bool TieneMarcasValidez);
