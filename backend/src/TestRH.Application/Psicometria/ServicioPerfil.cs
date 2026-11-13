using TestRH.Application.Gestion;
using TestRH.Application.IA;
using TestRH.Domain.Psicometria;

namespace TestRH.Application.Psicometria;

public sealed record DimensionPerfilDto(
    string InstrumentoCodigo,
    string DimensionCodigo,
    string DimensionNombre,
    decimal? ValorBruto,
    decimal? Percentil,
    string? Descriptor,
    decimal? RequeridoMinimo,
    decimal? RequeridoMaximo,
    string? Estado);

public sealed record PerfilEvaluacionDto(Guid EvaluacionId, DateTime? FechaCorreccion, IReadOnlyList<DimensionPerfilDto> Dimensiones);

/// <summary>
/// Contraste entre el perfil calculado y el requerido del puesto (RF-06, contrato C-6). Se calcula al pedirlo y no se guarda.
/// Implementa C-6 interno para el módulo de IA y alimenta el C-6 REST. Sin identidad: no trae candidato, puesto ni empresa.
/// </summary>
public sealed class ServicioPerfil(
    IPsicometriaRepositorio repo,
    IPerfilRequeridoLectura requerido,
    IResultadoValidezRepositorio validez) : IPerfilCalculadoLectura
{
    /// <summary>Null si la evaluación o su postulación no existen.</summary>
    public async Task<PerfilEvaluacionDto?> CalcularAsync(Guid evaluacionId, CancellationToken ct = default)
    {
        var ev = await repo.ObtenerEvaluacionCompletaAsync(evaluacionId, ct);
        if (ev is null) return null;
        var postulacion = await repo.ObtenerPostulacionAsync(ev.PostulacionId, ct);
        if (postulacion is null) return null;

        var instrumentos = await repo.ObtenerInstrumentosCompletosAsync(ev.Instrumentos.Select(i => i.InstrumentoId).ToList(), ct);
        var dimensiones = instrumentos.SelectMany(i => i.Dimensiones.Select(d => (Instrumento: i, Dimension: d)))
            .ToDictionary(x => x.Dimension.Id);
        var rangos = (await requerido.ObtenerPorPuestoAsync(postulacion.PuestoId, ct))
            .ToDictionary(r => (r.InstrumentoCodigo, r.DimensionCodigo));

        var filas = new List<DimensionPerfilDto>();
        var vistas = new HashSet<(string, string)>();
        foreach (var p in ev.Puntajes.Where(p => p.Nivel == NivelesPuntaje.Dimension && p.DimensionId is not null))
        {
            if (!dimensiones.TryGetValue(p.DimensionId!.Value, out var x)) continue;
            var clave = (x.Instrumento.Codigo, x.Dimension.Codigo);
            vistas.Add(clave);
            rangos.TryGetValue(clave, out var rango);
            var descriptor = x.Dimension.Baremos.FirstOrDefault(b => p.ValorBruto >= b.PuntajeDesde && p.ValorBruto <= b.PuntajeHasta)?.Descriptor;
            filas.Add(new DimensionPerfilDto(
                clave.Item1, clave.Item2, x.Dimension.Nombre, p.ValorBruto, p.Percentil, descriptor,
                rango?.ValorMin, rango?.ValorMax,
                ContrasteDimension.Calcular(p.Percentil, rango?.ValorMin, rango?.ValorMax)));
        }

        // Dimensiones requeridas que la batería no evaluó: se muestran sin puntaje y sin estado.
        var nombres = dimensiones.Values.ToDictionary(v => (v.Instrumento.Codigo, v.Dimension.Codigo), v => v.Dimension.Nombre);
        foreach (var r in rangos.Values.Where(r => !vistas.Contains((r.InstrumentoCodigo, r.DimensionCodigo))))
            filas.Add(new DimensionPerfilDto(
                r.InstrumentoCodigo, r.DimensionCodigo,
                nombres.GetValueOrDefault((r.InstrumentoCodigo, r.DimensionCodigo), r.DimensionCodigo),
                null, null, null, r.ValorMin, r.ValorMax, null));

        return new PerfilEvaluacionDto(ev.Id, ev.FechaCorreccion, filas);
    }

    // C-6 interno (módulo de IA): perfil con rango, estado y marcas de validez por detector.
    async Task<PerfilCalculadoIA?> IPerfilCalculadoLectura.ObtenerAsync(Guid evaluacionId, CancellationToken ct)
    {
        var perfil = await CalcularAsync(evaluacionId, ct);
        if (perfil is null) return null;
        var ev = await repo.ObtenerEvaluacionCompletaAsync(evaluacionId, ct);
        var marcas = (await validez.ListarPorEvaluacionAsync(evaluacionId, ct))
            .Select(r => new MarcaValidezIA(r.Detector, r.Marcado)).ToList();
        var dims = perfil.Dimensiones
            .Where(d => d.ValorBruto is not null)
            .Select(d => new DimensionAnonimaIA(d.DimensionCodigo, d.DimensionNombre, d.ValorBruto!.Value, d.Percentil,
                d.Descriptor, d.RequeridoMinimo, d.RequeridoMaximo, d.Estado))
            .ToList();
        return new PerfilCalculadoIA(ev!.Estado == EstadosEvaluacion.Corregida, dims, marcas);
    }
}
