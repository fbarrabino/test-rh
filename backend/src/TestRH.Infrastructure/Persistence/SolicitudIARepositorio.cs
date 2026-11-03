using Microsoft.EntityFrameworkCore;
using TestRH.Application.IA;
using TestRH.Domain.IA;

namespace TestRH.Infrastructure.Persistence;

/// <summary>SolicitudIA con EF Core (RF-10): una fila por llamada al proveedor, solo metadatos.</summary>
public sealed class SolicitudIARepositorio(AppDbContext db) : IRegistroSolicitudesIA
{
    public async Task RegistrarAsync(SolicitudIARegistro s, CancellationToken ct = default)
    {
        db.SolicitudesIA.Add(SolicitudIA.Registrar(
            s.Id, s.EvaluacionId, s.Tipo.ToString(), s.FechaHora, s.Resultado, s.ModeloVersion, s.DuracionMs));
        await db.SaveChangesAsync(ct);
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
}
