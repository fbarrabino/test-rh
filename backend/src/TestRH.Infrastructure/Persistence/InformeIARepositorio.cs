using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TestRH.Application.IA;
using TestRH.Domain.IA;

namespace TestRH.Infrastructure.Persistence;

/// <summary>InformeIA con EF Core (RF-09). Guarda cada generación y devuelve la más reciente.</summary>
public sealed class InformeIARepositorio(AppDbContext db) : IInformeIARepositorio
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<InformeIAGuardado?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default)
    {
        var i = await db.InformesIA
            .AsNoTracking()
            .Where(x => x.EvaluacionId == evaluacionId)
            .OrderByDescending(x => x.FechaGeneracion)
            .FirstOrDefaultAsync(ct);
        return i is null
            ? null
            : new InformeIAGuardado(
                i.EvaluacionId,
                JsonSerializer.Deserialize<ContenidoInformeIA>(i.Contenido, Json)!,
                JsonSerializer.Deserialize<List<string>>(i.GuiaEntrevista, Json)!,
                i.ModeloVersion,
                i.DuracionMs,
                i.FechaGeneracion);
    }

    public async Task GuardarAsync(InformeIAGuardado informe, CancellationToken ct = default)
    {
        db.InformesIA.Add(InformeIA.Crear(
            informe.EvaluacionId,
            JsonSerializer.Serialize(informe.Contenido, Json),
            JsonSerializer.Serialize(informe.GuiaEntrevista, Json),
            informe.ModeloVersion,
            informe.DuracionMs,
            informe.FechaGeneracion));
        await db.SaveChangesAsync(ct);
    }
}
