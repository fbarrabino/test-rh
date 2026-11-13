using TestRH.Application.Persistencia;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Psicometria;

/// <summary>
/// Gestión de instrumentos psicológicos, versionado inmutable, importación C-12 y baterías (RF-03, EVA-01).
/// </summary>
public sealed class InstrumentoService(IPsicometriaRepositorio repo, IUnidadDeTrabajo unidadDeTrabajo, IContratoPuestos puestos) : ICatalogoInstrumentos
{
    public async Task<IReadOnlyList<InstrumentoResumenDto>> ListarAsync(CancellationToken ct = default)
    {
        var instrumentos = await repo.ListarInstrumentosAsync(ct);
        var usados = await repo.ObtenerInstrumentosUsadosIdsAsync(ct);

        return instrumentos
            .OrderBy(i => i.Codigo)
            .ThenByDescending(i => i.Version)
            .Select(i => new InstrumentoResumenDto(
                i.Id,
                i.Codigo,
                i.Nombre,
                i.Version,
                i.TipoCorreccion,
                i.Activo,
                i.Dimensiones.Count,
                i.Items.Count,
                usados.Contains(i.Id)))
            .ToList();
    }

    public async Task<InstrumentoDetalleDto?> ObtenerAsync(Guid id, CancellationToken ct = default)
    {
        var inst = await repo.ObtenerInstrumentoCompletoAsync(id, ct);
        if (inst is null) return null;

        var usado = await repo.FueUsadoEnEvaluacionAsync(id, ct);
        return ADtoDetalle(inst, usado);
    }

    public async Task<ResultadoOperacion<InstrumentoDetalleDto>> CrearAsync(GuardarInstrumentoRequest req, CancellationToken ct = default)
    {
        var errores = ValidarSolicitud(req);
        if (errores.Count > 0) return ResultadoOperacion<InstrumentoDetalleDto>.Fallo(errores);

        var codigo = req.Codigo.Trim().ToUpperInvariant();
        var ultimaVersion = await repo.ObtenerUltimaVersionAsync(codigo, ct);
        var nuevaVersion = ultimaVersion + 1;

        try
        {
            var instrumento = Instrumento.Crear(codigo, req.Nombre, nuevaVersion, req.TipoCorreccion, req.Activo);
            PoblarEstructura(instrumento, req);

            await repo.AgregarInstrumentoAsync(instrumento, ct);
            await repo.GuardarCambiosAsync(ct);

            return ResultadoOperacion<InstrumentoDetalleDto>.Ok(ADtoDetalle(instrumento, usado: false));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ResultadoOperacion<InstrumentoDetalleDto>.Fallo(ex.Message);
        }
    }

    /// <summary>
    /// ADR 0002: si la versión ya fue usada en una evaluación, es inmutable y editarla crea una versión nueva.
    /// Si aún no fue usada, se actualiza en el lugar. En los dos casos es una sola unidad de trabajo (EVA-01):
    /// si algo falla a mitad, no se confirma nada y el instrumento queda como estaba.
    /// </summary>
    public async Task<ResultadoOperacion<InstrumentoDetalleDto>> EditarAsync(Guid id, GuardarInstrumentoRequest req, CancellationToken ct = default)
    {
        var actual = await repo.ObtenerInstrumentoCompletoAsync(id, ct);
        if (actual is null) return ResultadoOperacion<InstrumentoDetalleDto>.Fallo("El instrumento no existe.");

        var errores = ValidarSolicitud(req);
        if (errores.Count > 0) return ResultadoOperacion<InstrumentoDetalleDto>.Fallo(errores);

        var fueUsado = await repo.FueUsadoEnEvaluacionAsync(id, ct);

        try
        {
            if (fueUsado)
            {
                var ultimaVersion = await repo.ObtenerUltimaVersionAsync(actual.Codigo, ct);
                Instrumento? nuevaVersion = null;
                await unidadDeTrabajo.EjecutarAsync(async ctUnidad =>
                {
                    nuevaVersion = Instrumento.Crear(
                        actual.Codigo,
                        req.Nombre,
                        ultimaVersion + 1,
                        req.TipoCorreccion,
                        req.Activo);
                    PoblarEstructura(nuevaVersion, req);
                    await repo.AgregarInstrumentoAsync(nuevaVersion, ctUnidad);
                }, ct);

                return ResultadoOperacion<InstrumentoDetalleDto>.Ok(ADtoDetalle(nuevaVersion!, usado: false));
            }

            await unidadDeTrabajo.EjecutarAsync(async ctUnidad =>
            {
                actual.ActualizarDatos(req.Nombre, req.TipoCorreccion, req.Activo);
                await repo.ReemplazarEstructuraInstrumentoAsync(actual, () => PoblarEstructura(actual, req), ctUnidad);
            }, ct);

            return ResultadoOperacion<InstrumentoDetalleDto>.Ok(ADtoDetalle(actual, usado: false));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ResultadoOperacion<InstrumentoDetalleDto>.Fallo(ex.Message);
        }
    }

    public async Task<ResultadoOperacion<InstrumentoResumenDto>> CambiarEstadoAsync(Guid id, bool activo, CancellationToken ct = default)
    {
        var inst = await repo.ObtenerInstrumentoCompletoAsync(id, ct);
        if (inst is null) return ResultadoOperacion<InstrumentoResumenDto>.Fallo("El instrumento no existe.");

        inst.CambiarEstado(activo);
        await repo.GuardarCambiosAsync(ct);

        var usado = await repo.FueUsadoEnEvaluacionAsync(id, ct);
        return ResultadoOperacion<InstrumentoResumenDto>.Ok(new InstrumentoResumenDto(
            inst.Id, inst.Codigo, inst.Nombre, inst.Version, inst.TipoCorreccion, inst.Activo,
            inst.Dimensiones.Count, inst.Items.Count, usado));
    }

    /// <summary>Contrato C-12: importación completa desde plantilla JSON.</summary>
    public async Task<ResultadoOperacion<InstrumentoDetalleDto>> ImportarJsonAsync(ImportarInstrumentoRequest json, CancellationToken ct = default)
    {
        if (json is null || json.Instrumento is null)
            return ResultadoOperacion<InstrumentoDetalleDto>.Fallo("El archivo JSON del instrumento no tiene el formato esperado.");

        var origen = json.Origen?.Trim().ToUpperInvariant();
        if (origen is not ("FICTICIO" or "REAL"))
            return ResultadoOperacion<InstrumentoDetalleDto>.Fallo("El campo 'origen' es obligatorio y debe ser 'FICTICIO' o 'REAL'.");

        var baremosPorDim = (json.Baremos ?? [])
            .GroupBy(b => b.DimensionCodigo?.Trim().ToUpperInvariant() ?? "")
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<BaremoDto>)g.Select(b => new BaremoDto(b.PuntajeDesde, b.PuntajeHasta, b.Percentil, b.Descriptor)).ToList());

        var clavesPorItem = (json.Claves ?? [])
            .GroupBy(c => c.ItemOrden)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<ClaveEntradaDto>)g.Select(c => new ClaveEntradaDto(c.DimensionCodigo, c.Peso, c.Invertido)).ToList());

        var req = new GuardarInstrumentoRequest(
            Codigo: json.Instrumento.Codigo,
            Nombre: json.Instrumento.Nombre,
            TipoCorreccion: json.Instrumento.TipoCorreccion,
            Activo: true,
            Dimensiones: (json.Dimensiones ?? []).Select(d =>
            {
                var cod = d.Codigo?.Trim().ToUpperInvariant() ?? "";
                baremosPorDim.TryGetValue(cod, out var baremos);
                return new DimensionEntradaDto(cod, d.Nombre, baremos ?? []);
            }).ToList(),
            Items: (json.Items ?? []).Select(i =>
            {
                clavesPorItem.TryGetValue(i.Orden, out var claves);
                return new ItemEntradaDto(
                    i.Orden,
                    i.Enunciado,
                    i.EsDeseabilidadSocial,
                    (i.Opciones ?? []).Select(o => new OpcionEntradaDto(o.Orden, o.Texto, o.Valor)).ToList(),
                    claves ?? []);
            }).ToList(),
            Umbrales: json.Umbrales ?? []);

        return await CrearAsync(req, ct);
    }

    // ---------- Tests predeterminados por puesto ----------

    public async Task<IReadOnlyList<PlantillaPredeterminadaDto>> ListarPlantillasPredeterminadasAsync(CancellationToken ct = default)
    {
        var instrumentos = await repo.ListarInstrumentosAsync(ct);
        var instalados = instrumentos
            .GroupBy(i => i.Codigo, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.OrderByDescending(i => i.Version).First().Id,
                StringComparer.OrdinalIgnoreCase);

        return PlantillasPredeterminadasPsicometria.ObtenerTodas(instalados);
    }

    public async Task<ResultadoOperacion<InstrumentoDetalleDto>> InstalarPlantillaPredeterminadaAsync(string codigo, CancellationToken ct = default)
    {
        var codigoNorm = codigo?.Trim().ToUpperInvariant() ?? "";
        var plantilla = PlantillasPredeterminadasPsicometria.ObtenerTodas()
            .FirstOrDefault(p => string.Equals(p.Codigo, codigoNorm, StringComparison.OrdinalIgnoreCase));

        if (plantilla is null)
            return ResultadoOperacion<InstrumentoDetalleDto>.Fallo($"No existe un test predeterminado con el código '{codigoNorm}'.");

        var existentes = await repo.ListarInstrumentosAsync(ct);
        var actual = existentes
            .Where(i => string.Equals(i.Codigo, plantilla.Codigo, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(i => i.Version)
            .FirstOrDefault();

        if (actual is not null)
        {
            var completo = await repo.ObtenerInstrumentoCompletoAsync(actual.Id, ct);
            if (completo is not null)
            {
                if (!completo.Activo)
                {
                    completo.CambiarEstado(true);
                    await repo.GuardarCambiosAsync(ct);
                }
                var usado = await repo.FueUsadoEnEvaluacionAsync(completo.Id, ct);
                return ResultadoOperacion<InstrumentoDetalleDto>.Ok(ADtoDetalle(completo, usado));
            }
        }

        return await CrearAsync(plantilla.Definicion, ct);
    }

    // ---------- Baterías ----------

    public async Task<IReadOnlyList<BateriaDto>> ListarBateriasAsync(CancellationToken ct = default)
    {
        var baterias = await repo.ListarBateriasAsync(ct);
        var instrumentos = (await repo.ListarInstrumentosAsync(ct)).ToDictionary(i => i.Id);

        return baterias.Select(b => ADtoBateria(b, instrumentos)).ToList();
    }

    public async Task<ResultadoOperacion<BateriaDto>> CrearBateriaAsync(CrearBateriaRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.Nombre))
            return ResultadoOperacion<BateriaDto>.Fallo("El nombre de la batería es obligatorio.");
        if (req.Instrumentos is null || req.Instrumentos.Count == 0)
            return ResultadoOperacion<BateriaDto>.Fallo("La batería debe incluir al menos un instrumento.");

        if (req.PuestoId is { } puestoId && !await puestos.ExistePuestoAsync(puestoId, ct))
            return ResultadoOperacion<BateriaDto>.Fallo("El puesto indicado no existe.");

        var ids = req.Instrumentos.Select(i => i.InstrumentoId).Distinct().ToList();
        var instrumentos = (await repo.ObtenerInstrumentosCompletosAsync(ids, ct)).ToDictionary(i => i.Id);

        try
        {
            var bateria = Bateria.Crear(req.Nombre, req.PuestoId, activa: true);
            foreach (var entrada in req.Instrumentos.OrderBy(i => i.Orden))
            {
                if (!instrumentos.TryGetValue(entrada.InstrumentoId, out var inst))
                    return ResultadoOperacion<BateriaDto>.Fallo("Uno de los instrumentos seleccionados no existe.");

                bateria.AgregarInstrumento(inst, entrada.Orden);
            }

            await repo.AgregarBateriaAsync(bateria, ct);
            await repo.GuardarCambiosAsync(ct);

            return ResultadoOperacion<BateriaDto>.Ok(ADtoBateria(bateria, instrumentos));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ResultadoOperacion<BateriaDto>.Fallo(ex.Message);
        }
    }

    /// <summary>
    /// Edita nombre e instrumentos de una batería (EVA-01). Solo instrumentos activos. Las evaluaciones ya asignadas
    /// conservan sus instrumentos y versiones (copia en EvaluacionInstrumento). Null si la batería no existe (404).
    /// </summary>
    public async Task<ResultadoOperacion<BateriaDto>?> EditarBateriaAsync(Guid id, EditarBateriaRequest req, CancellationToken ct = default)
    {
        var bateria = await repo.ObtenerBateriaAsync(id, ct);
        if (bateria is null) return null;

        if (string.IsNullOrWhiteSpace(req.Nombre))
            return ResultadoOperacion<BateriaDto>.Fallo("El nombre de la batería es obligatorio.");
        if (req.Instrumentos is null || req.Instrumentos.Count == 0)
            return ResultadoOperacion<BateriaDto>.Fallo("La batería debe incluir al menos un instrumento.");

        var ids = req.Instrumentos.Select(i => i.InstrumentoId).Distinct().ToList();
        var instrumentos = (await repo.ObtenerInstrumentosCompletosAsync(ids, ct)).ToDictionary(i => i.Id);
        if (ids.Any(i => !instrumentos.ContainsKey(i)))
            return ResultadoOperacion<BateriaDto>.Fallo("Uno de los instrumentos seleccionados no existe.");

        try
        {
            bateria.Renombrar(req.Nombre);
            bateria.ReemplazarInstrumentos(req.Instrumentos.Select(e => (instrumentos[e.InstrumentoId], e.Orden)).ToList());
            await repo.GuardarCambiosAsync(ct);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return ResultadoOperacion<BateriaDto>.Fallo(ex.Message);
        }

        var todos = (await repo.ListarInstrumentosAsync(ct)).ToDictionary(i => i.Id);
        return ResultadoOperacion<BateriaDto>.Ok(ADtoBateria(bateria, todos));
    }

    /// <summary>
    /// Activa o desactiva una batería (EVA-01). No se activa si alguno de sus instrumentos está inactivo.
    /// Una batería inactiva no se puede asignar ni desbloquear por código. Null si no existe (404).
    /// </summary>
    public async Task<ResultadoOperacion<BateriaDto>?> CambiarEstadoBateriaAsync(Guid id, bool activa, CancellationToken ct = default)
    {
        var bateria = await repo.ObtenerBateriaAsync(id, ct);
        if (bateria is null) return null;

        var todos = (await repo.ListarInstrumentosAsync(ct)).ToDictionary(i => i.Id);
        if (activa)
        {
            var inactivos = bateria.Instrumentos
                .Where(bi => !todos.TryGetValue(bi.InstrumentoId, out var inst) || !inst.Activo)
                .Select(bi => todos.TryGetValue(bi.InstrumentoId, out var inst) ? inst.Nombre : "Instrumento inexistente")
                .ToList();
            if (inactivos.Count > 0)
                return ResultadoOperacion<BateriaDto>.Fallo(
                    $"No se puede activar la batería: tiene instrumentos inactivos ({string.Join(", ", inactivos)}).");
        }

        bateria.CambiarEstado(activa);
        await repo.GuardarCambiosAsync(ct);
        return ResultadoOperacion<BateriaDto>.Ok(ADtoBateria(bateria, todos));
    }

    // ---------- Contrato C-8: ICatalogoInstrumentos ----------

    public async Task<IReadOnlyList<InstrumentoCatalogoDto>> ListarCatalogoVigenteAsync(CancellationToken ct = default)
    {
        var todos = await repo.ListarInstrumentosAsync(ct);
        return todos
            .Where(i => i.Activo)
            .GroupBy(i => i.Codigo)
            .Select(g => g.OrderByDescending(i => i.Version).First())
            .OrderBy(i => i.Codigo)
            .Select(i => new InstrumentoCatalogoDto(
                i.Id,
                i.Codigo,
                i.Nombre,
                i.Version,
                i.Dimensiones
                    .OrderBy(d => d.Codigo)
                    .Select(d => new DimensionCatalogoDto(d.Codigo, d.Nombre))
                    .ToList()))
            .ToList();
    }

    public async Task<bool> ExisteDimensionVigenteAsync(string instrumentoCodigo, string dimensionCodigo, CancellationToken ct = default)
    {
        var catalogo = await ListarCatalogoVigenteAsync(ct);
        var inst = catalogo.FirstOrDefault(i => string.Equals(i.Codigo, instrumentoCodigo?.Trim(), StringComparison.OrdinalIgnoreCase));
        return inst is not null &&
               inst.Dimensiones.Any(d => string.Equals(d.Codigo, dimensionCodigo?.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    // ---------- Validaciones y Mapeos privados ----------

    private static List<string> ValidarSolicitud(GuardarInstrumentoRequest req)
    {
        var errores = new List<string>();

        if (string.IsNullOrWhiteSpace(req.Codigo)) errores.Add("El código del instrumento es obligatorio.");
        if (string.IsNullOrWhiteSpace(req.Nombre)) errores.Add("El nombre del instrumento es obligatorio.");
        if (!TiposCorreccion.EsValido(req.TipoCorreccion))
            errores.Add($"El tipo de corrección '{req.TipoCorreccion}' no está soportado. Valores admitidos: {string.Join(", ", TiposCorreccion.Todos)}.");

        if (req.Dimensiones is null || req.Dimensiones.Count == 0)
            errores.Add("El instrumento debe definir al menos una dimensión.");

        if (req.Items is null || req.Items.Count == 0)
            errores.Add("El instrumento debe incluir al menos un ítem.");

        var codigosDim = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var dim in req.Dimensiones ?? [])
        {
            if (string.IsNullOrWhiteSpace(dim.Codigo) || string.IsNullOrWhiteSpace(dim.Nombre))
            {
                errores.Add("Todas las dimensiones deben tener código y nombre.");
                continue;
            }
            if (!codigosDim.Add(dim.Codigo.Trim()))
                errores.Add($"El código de dimensión '{dim.Codigo.Trim().ToUpperInvariant()}' está repetido.");

            ValidarTramosBaremoDto(dim.Codigo.Trim().ToUpperInvariant(), dim.Baremos ?? [], errores);
        }

        var ordenesItem = new HashSet<int>();
        foreach (var item in req.Items ?? [])
        {
            if (!ordenesItem.Add(item.Orden))
                errores.Add($"El orden de ítem {item.Orden} está repetido.");
            if (string.IsNullOrWhiteSpace(item.Enunciado))
                errores.Add($"El ítem {item.Orden} debe tener un enunciado.");
            if (item.Opciones is null || item.Opciones.Count < 2)
                errores.Add($"El ítem {item.Orden} debe tener al menos 2 opciones de respuesta.");

            foreach (var clave in item.Claves ?? [])
            {
                if (!codigosDim.Contains(clave.DimensionCodigo?.Trim() ?? ""))
                    errores.Add($"La clave del ítem {item.Orden} apunta a una dimensión inexistente ('{clave.DimensionCodigo}').");
                if (clave.Peso <= 0m)
                    errores.Add($"El peso de la clave en el ítem {item.Orden} debe ser mayor que cero.");
            }
        }

        return errores;
    }

    private static void ValidarTramosBaremoDto(string dimensionCodigo, IReadOnlyList<BaremoDto> tramos, List<string> errores)
    {
        if (tramos.Count == 0) return;

        foreach (var t in tramos)
        {
            if (t.PuntajeDesde > t.PuntajeHasta)
                errores.Add($"En la dimensión '{dimensionCodigo}', el tramo [{t.PuntajeDesde}..{t.PuntajeHasta}] tiene límite inicial mayor al final.");
            if (t.Percentil is < 0m or > 100m)
                errores.Add($"En la dimensión '{dimensionCodigo}', el percentil {t.Percentil} debe estar entre 0 y 100.");
            if (string.IsNullOrWhiteSpace(t.Descriptor))
                errores.Add($"En la dimensión '{dimensionCodigo}', todos los tramos de baremo deben tener descriptor.");
        }

        var ordenados = tramos.OrderBy(t => t.PuntajeDesde).ThenBy(t => t.PuntajeHasta).ToList();
        for (var i = 1; i < ordenados.Count; i++)
        {
            var ant = ordenados[i - 1];
            var act = ordenados[i];
            if (act.PuntajeDesde <= ant.PuntajeHasta)
            {
                errores.Add($"En la dimensión '{dimensionCodigo}', los tramos de baremo [{ant.PuntajeDesde}..{ant.PuntajeHasta}] y [{act.PuntajeDesde}..{act.PuntajeHasta}] se solapan.");
            }
            else if (act.PuntajeDesde - ant.PuntajeHasta > 1m)
            {
                errores.Add($"En la dimensión '{dimensionCodigo}', existe un hueco en el baremo entre {ant.PuntajeHasta} y {act.PuntajeDesde}.");
            }
        }
    }

    private static void PoblarEstructura(Instrumento instrumento, GuardarInstrumentoRequest req)
    {
        var mapaDimensiones = new Dictionary<string, Dimension>(StringComparer.OrdinalIgnoreCase);

        foreach (var d in req.Dimensiones)
        {
            var dim = instrumento.AgregarDimension(d.Codigo, d.Nombre);
            foreach (var b in d.Baremos ?? [])
            {
                dim.AgregarBaremo(b.PuntajeDesde, b.PuntajeHasta, b.Percentil, b.Descriptor);
            }
            mapaDimensiones[dim.Codigo] = dim;
        }

        foreach (var i in req.Items.OrderBy(x => x.Orden))
        {
            var item = instrumento.AgregarItem(i.Orden, i.Enunciado, i.EsDeseabilidadSocial);
            foreach (var o in i.Opciones.OrderBy(x => x.Orden))
            {
                item.AgregarOpcion(o.Orden, o.Texto, o.Valor);
            }

            var claves = i.Claves is { Count: > 0 }
                ? i.Claves
                : [new ClaveEntradaDto(mapaDimensiones.Values.First().Codigo, 1m, false)];

            foreach (var c in claves)
            {
                var dim = mapaDimensiones[c.DimensionCodigo.Trim()];
                item.AgregarClave(dim.Id, c.Peso, c.Invertido);
            }
        }

        foreach (var u in req.Umbrales ?? [])
        {
            instrumento.AgregarUmbral(u.Tipo, u.Valor);
        }
    }

    private static InstrumentoDetalleDto ADtoDetalle(Instrumento inst, bool usado)
    {
        var codigosPorDimId = inst.Dimensiones.ToDictionary(d => d.Id, d => d.Codigo);

        return new InstrumentoDetalleDto(
            inst.Id,
            inst.Codigo,
            inst.Nombre,
            inst.Version,
            inst.TipoCorreccion,
            inst.Activo,
            usado,
            inst.Dimensiones
                .OrderBy(d => d.Codigo)
                .Select(d => new DimensionDto(
                    d.Id,
                    d.Codigo,
                    d.Nombre,
                    d.Baremos
                        .OrderBy(b => b.PuntajeDesde)
                        .Select(b => new BaremoDto(b.PuntajeDesde, b.PuntajeHasta, b.Percentil, b.Descriptor))
                        .ToList()))
                .ToList(),
            inst.Items
                .OrderBy(i => i.Orden)
                .Select(i => new ItemDto(
                    i.Id,
                    i.Orden,
                    i.Enunciado,
                    i.EsDeseabilidadSocial,
                    i.Opciones
                        .OrderBy(o => o.Orden)
                        .Select(o => new OpcionRespuestaDto(o.Id, o.Orden, o.Texto, o.Valor))
                        .ToList(),
                    i.Claves
                        .Select(c => new ClaveCorreccionDto(
                            codigosPorDimId.GetValueOrDefault(c.DimensionId, ""),
                            c.Peso,
                            c.Invertido))
                        .ToList()))
                .ToList(),
            inst.Umbrales
                .Select(u => new UmbralValidezDto(u.Tipo, u.Valor))
                .ToList());
    }

    private static BateriaDto ADtoBateria(Bateria b, IReadOnlyDictionary<Guid, Instrumento> instrumentos) =>
        new(
            b.Id,
            b.PuestoId,
            b.Nombre,
            b.Activa,
            b.Instrumentos
                .OrderBy(bi => bi.Orden)
                .Select(bi =>
                {
                    instrumentos.TryGetValue(bi.InstrumentoId, out var inst);
                    return new BateriaInstrumentoItemDto(
                        bi.InstrumentoId,
                        inst?.Codigo ?? "",
                        inst?.Nombre ?? "Instrumento",
                        inst?.Version ?? 1,
                        bi.Orden);
                })
                .ToList(),
            CodigosAccesoPsicometria.ParaBateria(b.Id));
}
