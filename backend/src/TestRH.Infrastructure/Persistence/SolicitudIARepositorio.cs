using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TestRH.Application.IA;
using TestRH.Domain.IA;

namespace TestRH.Infrastructure.Persistence;

/// <summary>SolicitudIA con EF Core (RF-10): una fila por llamada al proveedor, solo metadatos.</summary>
public sealed class SolicitudIARepositorio(AppDbContext db, ILogger<SolicitudIARepositorio> log)
    : IRegistroSolicitudesIA, ISolicitudesIALectura
{
    /// <summary>
    /// Si no se puede guardar, no lanza: la fila sale del seguimiento (para no arrastrar el error al próximo
    /// SaveChanges del mismo contexto, por ejemplo el del informe) y queda una advertencia en el log, solo con metadatos.
    /// </summary>
    public async Task RegistrarAsync(SolicitudIARegistro s, CancellationToken ct = default)
    {
        SolicitudIA? fila = null;
        try
        {
            fila = SolicitudIA.Registrar(
                s.Id, s.EvaluacionId, s.Tipo.ToString(), s.FechaHora, s.Resultado, s.ModeloVersion, s.DuracionMs);
            db.SolicitudesIA.Add(fila);
            await db.SaveChangesAsync(ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            if (fila is not null) db.Entry(fila).State = EntityState.Detached;
            log.LogWarning(e, "No se pudo registrar la SolicitudIA {IntentoId} con resultado {Resultado}; el informe sigue su curso.",
                s.Id, s.Resultado);
        }
    }

    public Task<string?> ObtenerUltimoResultadoAsync(Guid evaluacionId, TipoSalidaIA tipo, CancellationToken ct = default)
    {
        var t = tipo.ToString();
        return db.SolicitudesIA
            .Where(s => s.EvaluacionId == evaluacionId && s.Tipo == t)
            .OrderByDescending(s => s.FechaHora)
            .Select(s => s.Resultado)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<PaginaSolicitudesIA> ConsultarAsync(FiltroSolicitudesIA filtro, int pagina, int tamanioPagina, CancellationToken ct = default)
    {
        var consulta = db.SolicitudesIA.AsNoTracking();
        if (filtro.Desde is { } desde) consulta = consulta.Where(s => s.FechaHora >= desde);
        if (filtro.Hasta is { } hasta) consulta = consulta.Where(s => s.FechaHora < hasta);
        if (filtro.Resultado is { } resultado) consulta = consulta.Where(s => s.Resultado == resultado);

        var totales = await consulta
            .GroupBy(s => s.Resultado)
            .Select(g => new TotalResultadoSolicitudIA(g.Key, g.Count(), g.Sum(s => (long)s.DuracionMs)))
            .ToListAsync(ct);

        var items = await consulta
            .OrderByDescending(s => s.FechaHora).ThenBy(s => s.Id)
            .Skip((pagina - 1) * tamanioPagina)
            .Take(tamanioPagina)
            .Select(s => new { s.Id, s.EvaluacionId, s.Tipo, s.FechaHora, s.Resultado, s.ModeloVersion, s.DuracionMs })
            .ToListAsync(ct);

        return new(
            items.Select(s => new SolicitudIARegistro(
                s.Id, s.EvaluacionId, Enum.Parse<TipoSalidaIA>(s.Tipo), s.FechaHora, s.Resultado, s.ModeloVersion, s.DuracionMs)).ToList(),
            totales);
    }
}
