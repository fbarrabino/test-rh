using Microsoft.EntityFrameworkCore;
using TestRH.Application.Persistencia;

namespace TestRH.Infrastructure.Persistence;

/// <summary>
/// Unit of Work sobre <see cref="AppDbContext"/> (RNF-06, ADR 0006). Corre dentro de la estrategia de ejecución
/// de EF Core, que es la forma admitida de abrir una transacción propia. Con éxito: guarda y confirma.
/// Con error: deshace, limpia el seguimiento de cambios para que nada quede pendiente y relanza.
/// </summary>
public sealed class UnidadDeTrabajo(AppDbContext db) : IUnidadDeTrabajo
{
    public Task EjecutarAsync(Func<CancellationToken, Task> operacion, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(operacion);

        var estrategia = db.Database.CreateExecutionStrategy();
        return estrategia.ExecuteAsync(async () =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(ct);
            db.EnUnidadDeTrabajo = true;
            try
            {
                await operacion(ct);
                await db.SaveChangesAsync(ct);
                await transaccion.CommitAsync(ct);
            }
            catch
            {
                await transaccion.RollbackAsync(CancellationToken.None);
                db.ChangeTracker.Clear();
                throw;
            }
            finally
            {
                db.EnUnidadDeTrabajo = false;
            }
        });
    }
}
