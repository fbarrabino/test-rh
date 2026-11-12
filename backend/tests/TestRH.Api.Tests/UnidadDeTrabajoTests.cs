using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TestRH.Domain.Gestion;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

// Datos ficticios. InMemory no tiene transacciones reales: acá se prueba que solo se guarda si la operación
// termina bien y que, si falla, no queda nada pendiente. La atomicidad real se verifica contra PostgreSQL en INT-01.
public class UnidadDeTrabajoTests
{
    private static readonly DateTime Fecha = new(2026, 11, 12, 15, 0, 0, DateTimeKind.Utc);

    private readonly DbContextOptions<AppDbContext> opciones = new DbContextOptionsBuilder<AppDbContext>()
        .UseInMemoryDatabase($"unidad-{Guid.NewGuid()}")
        .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
        .Options;

    private static Postulacion PostulacionFicticia() =>
        Postulacion.Crear(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Fecha);

    [Fact]
    public async Task Si_la_operacion_termina_bien_guarda_los_cambios()
    {
        var postulacion = PostulacionFicticia();
        await using (var db = new AppDbContext(opciones))
        {
            await new UnidadDeTrabajo(db).EjecutarAsync(_ =>
            {
                db.Postulaciones.Add(postulacion);
                return Task.CompletedTask;
            });
        }

        await using var otro = new AppDbContext(opciones);
        Assert.True(await otro.Postulaciones.AnyAsync(p => p.Id == postulacion.Id));
    }

    [Fact]
    public async Task Si_la_operacion_lanza_no_guarda_nada_limpia_lo_pendiente_y_relanza_la_misma_excepcion()
    {
        var postulacion = PostulacionFicticia();
        var falla = new InvalidOperationException("Falla ficticia.");
        await using (var db = new AppDbContext(opciones))
        {
            var lanzada = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new UnidadDeTrabajo(db).EjecutarAsync(_ =>
                {
                    db.Postulaciones.Add(postulacion);
                    throw falla;
                }));

            Assert.Same(falla, lanzada);
            Assert.Empty(db.ChangeTracker.Entries());

            // Un guardado posterior en el mismo contexto no arrastra lo que quedó a medias.
            await db.SaveChangesAsync();
        }

        await using var otro = new AppDbContext(opciones);
        Assert.False(await otro.Postulaciones.AnyAsync(p => p.Id == postulacion.Id));
    }

    [Fact]
    public async Task Una_modificacion_a_medias_de_una_entidad_existente_no_se_guarda()
    {
        var postulacion = PostulacionFicticia();
        await using (var db = new AppDbContext(opciones))
        {
            db.Postulaciones.Add(postulacion);
            await db.SaveChangesAsync();
        }

        await using (var db = new AppDbContext(opciones))
        {
            var cargada = await db.Postulaciones.SingleAsync(p => p.Id == postulacion.Id);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new UnidadDeTrabajo(db).EjecutarAsync(_ =>
                {
                    cargada.MarcarEvaluada();
                    throw new InvalidOperationException("Falla ficticia.");
                }));
        }

        await using var otro = new AppDbContext(opciones);
        Assert.Equal(Postulacion.EnEvaluacion, (await otro.Postulaciones.SingleAsync(p => p.Id == postulacion.Id)).Estado);
    }

    [Fact]
    public async Task Sin_operacion_falla_de_forma_explicita()
    {
        await using var db = new AppDbContext(opciones);
        await Assert.ThrowsAsync<ArgumentNullException>(() => new UnidadDeTrabajo(db).EjecutarAsync(null!));
    }
}
