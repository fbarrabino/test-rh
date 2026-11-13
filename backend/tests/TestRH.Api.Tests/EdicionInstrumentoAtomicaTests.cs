using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

// Datos ficticios. Editar una versión sin uso es una sola operación: todo o nada (EVA-01, RNF-06 Unit of Work).
public class EdicionInstrumentoAtomicaTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    [Fact]
    public async Task Editar_un_instrumento_sin_uso_guarda_en_una_sola_persistencia()
    {
        var (app, contador) = AppConContador();
        var gestion = await ClienteGestionAsync(app);
        var creado = await CrearAsync(gestion);

        contador.Reiniciar();
        var r = await gestion.PutAsJsonAsync($"/api/instrumentos/{creado.Id}", Solicitud(creado.Codigo, "Nombre editado ficticio", enunciado: "Enunciado editado"));

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal(1, contador.Guardados);
        var leido = await gestion.GetFromJsonAsync<InstrumentoDetalleDto>($"/api/instrumentos/{creado.Id}");
        Assert.Equal("Nombre editado ficticio", leido!.Nombre);
        Assert.Equal(creado.Version, leido.Version); // sin uso: se edita en el lugar
        Assert.All(leido.Items, i => Assert.StartsWith("Enunciado editado", i.Enunciado));
    }

    [Fact]
    public async Task Si_la_edicion_falla_a_mitad_no_queda_nada_persistido()
    {
        var (app, contador) = AppConContador();
        var gestion = await ClienteGestionAsync(app);
        var creado = await CrearAsync(gestion);

        // Pasa la validación de la solicitud, pero el dominio rechaza dos opciones con el mismo orden al reconstruir.
        var conFallaEnElDominio = Solicitud(creado.Codigo, "Nombre que no debe quedar", enunciado: "Enunciado que no debe quedar", ordenOpcionRepetido: true);
        contador.Reiniciar();
        var r = await gestion.PutAsJsonAsync($"/api/instrumentos/{creado.Id}", conFallaEnElDominio);

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(0, contador.Guardados);
        var leido = await gestion.GetFromJsonAsync<InstrumentoDetalleDto>($"/api/instrumentos/{creado.Id}");
        Assert.Equal(creado.Nombre, leido!.Nombre);
        Assert.Equal(creado.Items.Select(i => (i.Orden, i.Enunciado, i.Opciones.Count)), leido.Items.Select(i => (i.Orden, i.Enunciado, i.Opciones.Count)));
        Assert.Equal(creado.Dimensiones.Select(d => d.Codigo), leido.Dimensiones.Select(d => d.Codigo));
    }

    // ---------- Auxiliares ----------

    private static GuardarInstrumentoRequest Solicitud(string codigo, string nombre, string enunciado, bool ordenOpcionRepetido = false) =>
        new(
            Codigo: codigo,
            Nombre: nombre,
            TipoCorreccion: "SUMA_SIMPLE",
            Activo: true,
            Dimensiones: [new DimensionEntradaDto("ORDEN", "Orden ficticio", [new BaremoDto(1m, 4m, 50m, "Medio")])],
            Items:
            [
                new ItemEntradaDto(1, $"{enunciado} uno.", false, [
                    new OpcionEntradaDto(1, "Rara vez", 1m),
                    new OpcionEntradaDto(ordenOpcionRepetido ? 1 : 2, "Frecuentemente", 2m),
                ], [new ClaveEntradaDto("ORDEN", 1m, false)]),
                new ItemEntradaDto(2, $"{enunciado} dos.", false, [
                    new OpcionEntradaDto(1, "Rara vez", 1m),
                    new OpcionEntradaDto(2, "Frecuentemente", 2m),
                ], [new ClaveEntradaDto("ORDEN", 1m, false)]),
            ]);

    private static async Task<InstrumentoDetalleDto> CrearAsync(HttpClient gestion)
    {
        var codigo = $"ATO-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var r = await gestion.PostAsJsonAsync("/api/instrumentos", Solicitud(codigo, "Cuestionario Ficticio Atómico", "Enunciado original"));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;
    }

    private static async Task<HttpClient> ClienteGestionAsync(WebApplicationFactory<Program> app) =>
        (await EscenarioEvaluaciones.CrearClienteAsync(app.CreateClient(), Roles.Reclutador)).Cliente;

    /// <summary>Misma API en memoria, con una base propia y un contador de SaveChanges.</summary>
    private (WebApplicationFactory<Program> App, ContadorGuardados Contador) AppConContador()
    {
        var contador = new ContadorGuardados();
        var baseDeDatos = $"testrh-atomica-{Guid.NewGuid()}";
        var app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<DbContextOptions<AppDbContext>>();
            s.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            s.AddDbContext<AppDbContext>(o => o
                .UseInMemoryDatabase(baseDeDatos)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .AddInterceptors(contador));
        }));

        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
        return (app, contador);
    }

    private sealed class ContadorGuardados : SaveChangesInterceptor
    {
        private int guardados;
        public int Guardados => Volatile.Read(ref guardados);
        public void Reiniciar() => Interlocked.Exchange(ref guardados, 0);

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref guardados);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}
