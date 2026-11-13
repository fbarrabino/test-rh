namespace TestRH.Application.IA;

/// <summary>Consulta de las solicitudes al proveedor de IA para el Administrador (IA-05, RF-10).</summary>
public interface IConsultaSolicitudesIA
{
    Task<ResultadoConsultaSolicitudesIA> ConsultarAsync(ConsultaSolicitudesIA consulta, CancellationToken ct = default);
}

/// <summary>
/// Valida los parámetros, pide la página filtrada y arma el resumen (cantidad, duración promedio y tasa de error)
/// sobre el mismo filtro. El rol se exige en el controlador; acá solo hay metadatos, ningún dato de personas.
/// </summary>
public sealed class ServicioConsultaSolicitudesIA(ISolicitudesIALectura lectura) : IConsultaSolicitudesIA
{
    public const int PageSizePorDefecto = 20;
    public const int PageSizeMaximo = 100;

    public async Task<ResultadoConsultaSolicitudesIA> ConsultarAsync(ConsultaSolicitudesIA consulta, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(consulta);

        var errores = new List<string>();
        if (consulta.Page < 1)
            errores.Add("page tiene que ser 1 o mayor.");
        if (consulta.PageSize is < 1 or > PageSizeMaximo)
            errores.Add($"pageSize tiene que estar entre 1 y {PageSizeMaximo}.");
        else if (consulta.Page >= 1 && (long)(consulta.Page - 1) * consulta.PageSize > int.MaxValue)
            errores.Add("page está fuera de rango.");
        if (consulta.Desde > consulta.Hasta)
            errores.Add("desde no puede ser posterior a hasta.");

        string? resultado = null;
        if (!string.IsNullOrWhiteSpace(consulta.Resultado))
        {
            var pedido = consulta.Resultado.Trim();
            resultado = ResultadosSolicitudIA.Todos.FirstOrDefault(r => string.Equals(r, pedido, StringComparison.OrdinalIgnoreCase));
            if (resultado is null)
                errores.Add($"resultado tiene que ser uno de: {string.Join(", ", ResultadosSolicitudIA.Todos)}.");
        }

        if (errores.Count > 0) return new(null, errores);

        var filtro = new FiltroSolicitudesIA(consulta.Desde?.UtcDateTime, consulta.Hasta?.UtcDateTime, resultado);
        var pagina = await lectura.ConsultarAsync(filtro, consulta.Page, consulta.PageSize, ct);

        var resumen = Resumen(pagina.Totales);
        var items = pagina.Items
            .Select(s => new SolicitudIADto(s.Id, s.EvaluacionId, s.Tipo.ToString(), s.FechaHora, s.Resultado, s.ModeloVersion, s.DuracionMs))
            .ToList();
        return new(new SolicitudesIAPaginaDto(items, consulta.Page, consulta.PageSize, resumen.Cantidad, resumen), []);
    }

    private static ResumenSolicitudesIADto Resumen(IReadOnlyList<TotalResultadoSolicitudIA> totales)
    {
        var cantidad = totales.Sum(t => t.Cantidad);
        var porResultado = ResultadosSolicitudIA.Todos.ToDictionary(r => r, r => totales.Where(t => t.Resultado == r).Sum(t => t.Cantidad));
        if (cantidad == 0) return new(0, 0, 0m, porResultado);

        var duracionTotal = totales.Sum(t => t.DuracionTotalMs);
        var noExitosas = cantidad - porResultado[ResultadosSolicitudIA.Exitosa];
        return new(
            cantidad,
            (int)Math.Round((decimal)duracionTotal / cantidad, MidpointRounding.AwayFromZero),
            Math.Round((decimal)noExitosas / cantidad, 4, MidpointRounding.AwayFromZero),
            porResultado);
    }
}
