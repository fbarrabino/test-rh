using Microsoft.EntityFrameworkCore;
using TestRH.Application.IA;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

// Datos ficticios.
public class InformeIARepositorioTests
{
    private static readonly Guid EvaluacionId = Guid.Parse("00000000-0000-0000-0000-0000000000e1");
    private readonly DbContextOptions<AppDbContext> opciones =
        new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase($"informes-{Guid.NewGuid()}").Options;

    private static InformeIAGuardado Informe(string resumen, DateTime fecha) => new(
        EvaluacionId,
        new ContenidoInformeIA(resumen, [new DimensionInformeIA("D1", "Organización", "Percentil 70.")], ["Coincide."], [], ["Prioridades."]),
        ["¿Cómo organizás una semana con dos entregas?"],
        "modelo-ficticio",
        1200,
        fecha);

    [Fact]
    public async Task Guarda_y_recupera_el_contenido_y_la_guia_desde_otro_contexto()
    {
        var guardado = Informe("Perfil FICTICIO.", new DateTime(2026, 11, 2, 14, 0, 0, DateTimeKind.Utc));
        await using (var db = new AppDbContext(opciones)) await new InformeIARepositorio(db).GuardarAsync(guardado);

        await using var otro = new AppDbContext(opciones);
        var leido = await new InformeIARepositorio(otro).ObtenerAsync(EvaluacionId);

        Assert.NotNull(leido);
        Assert.Equal(guardado.Contenido.Resumen, leido.Contenido.Resumen);
        Assert.Equal(guardado.Contenido.Dimensiones, leido.Contenido.Dimensiones);
        Assert.Equal(guardado.Contenido.Coincidencias, leido.Contenido.Coincidencias);
        Assert.Equal(guardado.Contenido.AspectosAProfundizar, leido.Contenido.AspectosAProfundizar);
        Assert.Equal(guardado.GuiaEntrevista, leido.GuiaEntrevista);
        Assert.Equal((guardado.ModeloVersion, guardado.DuracionMs, guardado.FechaGeneracion), (leido.ModeloVersion, leido.DuracionMs, leido.FechaGeneracion));
    }

    [Fact]
    public async Task Conserva_cada_generacion_y_devuelve_la_mas_reciente()
    {
        await using var db = new AppDbContext(opciones);
        var repo = new InformeIARepositorio(db);
        await repo.GuardarAsync(Informe("Segundo.", new DateTime(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc)));
        await repo.GuardarAsync(Informe("Primero.", new DateTime(2026, 11, 2, 9, 0, 0, DateTimeKind.Utc)));

        Assert.Equal("Segundo.", (await repo.ObtenerAsync(EvaluacionId))!.Contenido.Resumen);
        Assert.Equal(2, await db.InformesIA.CountAsync());
        Assert.Null(await repo.ObtenerAsync(Guid.NewGuid()));
    }
}
