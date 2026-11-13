using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.IA;
using TestRH.Domain;
using TestRH.Domain.IA;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

// Datos ficticios. Consulta de SolicitudIA (IA-05, RF-10): solo el Administrador; cada llamada al proveedor deja su fila.
public class SolicitudesIAEndpointsTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    private const string Url = "/api/ia/solicitudes";
    private static readonly DateTime Base = new(2026, 11, 3, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task El_administrador_consulta_paginado_con_filtros_por_fecha_y_resultado_y_un_resumen()
    {
        var app = App();
        await SembrarAsync(app,
            (ResultadosSolicitudIA.Exitosa, Base, 1000),
            (ResultadosSolicitudIA.Error, Base.AddMinutes(10), 200),
            (ResultadosSolicitudIA.Timeout, Base.AddMinutes(20), 30000),
            (ResultadosSolicitudIA.Exitosa, Base.AddHours(1), 900)); // fuera del rango: hasta es exclusiva
        var admin = ClienteConRol(app, Roles.Administrador);

        var pagina = await admin.GetFromJsonAsync<SolicitudesIAPaginaDto>(
            $"{Url}?desde=2026-11-03T09:00:00Z&hasta=2026-11-03T10:00:00Z&page=1&pageSize=2");
        var exitosas = await admin.GetFromJsonAsync<SolicitudesIAPaginaDto>($"{Url}?resultado=Exitosa");

        Assert.Equal((1, 2, 3), (pagina!.Page, pagina.PageSize, pagina.Total));
        Assert.Equal([ResultadosSolicitudIA.Timeout, ResultadosSolicitudIA.Error], pagina.Items.Select(s => s.Resultado));
        Assert.Equal((3, 10400, 0.6667m), (pagina.Resumen.Cantidad, pagina.Resumen.DuracionPromedioMs, pagina.Resumen.TasaError));
        Assert.Equal(1, pagina.Resumen.PorResultado[ResultadosSolicitudIA.Exitosa]);
        Assert.Equal(2, exitosas!.Total);
        Assert.All(exitosas.Items, s => Assert.Equal(ResultadosSolicitudIA.Exitosa, s.Resultado));
        Assert.Equal(0m, exitosas.Resumen.TasaError);
    }

    [Theory]
    [InlineData(Roles.Reclutador)]
    [InlineData(Roles.Empresa)]
    [InlineData(Roles.Candidato)]
    public async Task Solo_el_administrador_consulta_el_resto_recibe_403(string rol)
    {
        var respuesta = await ClienteConRol(factory, rol).GetAsync(Url);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task Sin_token_recibe_401()
    {
        var respuesta = await factory.CreateClient().GetAsync(Url);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("page=abc")]
    [InlineData("desde=2026-11-04T00:00:00Z&hasta=2026-11-03T00:00:00Z")]
    [InlineData("resultado=Otro")]
    public async Task Parametros_invalidos_devuelven_400_con_ProblemDetails(string query)
    {
        var respuesta = await ClienteConRol(factory, Roles.Administrador).GetAsync($"{Url}?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        var problema = await respuesta.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotEmpty(problema!.Errors);
    }

    [Theory]
    [InlineData(null)] // adaptador Fake: la llamada sale bien
    [InlineData(ResultadosSolicitudIA.Error)]
    [InlineData(ResultadosSolicitudIA.Timeout)]
    [InlineData(ResultadosSolicitudIA.ProveedorNoDisponible)]
    public async Task Cada_llamada_al_proveedor_deja_su_fila_con_el_resultado_correcto_y_sin_contenido(string? fallo)
    {
        var app = App(proveedorQueFalla: fallo);
        var e = await EvaluacionCorregidaAsync(app);
        var evaluacionId = e.Asignada.Id;

        var generar = await e.Reclutador.PostAsync($"/api/evaluaciones/{evaluacionId}/informe", null);
        var pagina = await ClienteConRol(app, Roles.Administrador).GetFromJsonAsync<SolicitudesIAPaginaDto>(Url);

        Assert.Equal(fallo is null ? HttpStatusCode.OK : HttpStatusCode.ServiceUnavailable, generar.StatusCode);
        var fila = Assert.Single(pagina!.Items);
        Assert.Equal(evaluacionId, fila.EvaluacionId);
        Assert.Equal(fallo ?? ResultadosSolicitudIA.Exitosa, fila.Resultado);
        Assert.Equal(fallo is null ? "fake-determinista-1" : "sin-respuesta", fila.ModeloVersion);

        // Ni la respuesta del endpoint ni la tabla llevan el prompt o el texto del informe.
        var json = await (await ClienteConRol(app, Roles.Administrador).GetAsync(Url)).Content.ReadAsStringAsync();
        Assert.DoesNotContain("Estilo ficticio", json, StringComparison.OrdinalIgnoreCase); // nombre de la dimensión enviada
        Assert.DoesNotContain("Informe FICTICIO", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Sos un asistente", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Si_el_guardado_del_registro_falla_el_informe_igual_se_genera_y_se_guarda()
    {
        var app = App(fallaAlGuardarSolicitud: true);
        var e = await EvaluacionCorregidaAsync(app);
        var (evaluacionId, reclutador) = (e.Asignada.Id, e.Reclutador);

        var generar = await reclutador.PostAsync($"/api/evaluaciones/{evaluacionId}/informe", null);
        var consultado = await reclutador.GetFromJsonAsync<InformeIADto>($"/api/evaluaciones/{evaluacionId}/informe");
        var pagina = await ClienteConRol(app, Roles.Administrador).GetFromJsonAsync<SolicitudesIAPaginaDto>(Url);

        Assert.Equal(HttpStatusCode.OK, generar.StatusCode);
        Assert.Equal(EstadosInformeIA.Generado, (await generar.Content.ReadFromJsonAsync<InformeIADto>())!.Estado);
        Assert.Equal(EstadosInformeIA.Generado, consultado!.Estado);
        Assert.Equal(0, pagina!.Total);
    }

    // ---------- Auxiliares ----------

    /// <summary>Misma API con base propia; opcionalmente un proveedor que falla (detrás del decorador) o un guardado de SolicitudIA que falla.</summary>
    private WebApplicationFactory<Program> App(string? proveedorQueFalla = null, bool fallaAlGuardarSolicitud = false)
    {
        var baseDeDatos = $"testrh-solicitudes-{Guid.NewGuid()}";
        var app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<DbContextOptions<AppDbContext>>();
            s.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            s.AddDbContext<AppDbContext>(o =>
            {
                o.UseInMemoryDatabase(baseDeDatos).ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning));
                if (fallaAlGuardarSolicitud) o.AddInterceptors(new FallaAlGuardarSolicitudIA());
            });

            if (proveedorQueFalla is not null)
            {
                s.RemoveAll<IClienteIA>();
                s.AddScoped<IClienteIA>(sp => new ClienteIAAnonimizador(
                    new ProveedorQueFalla(proveedorQueFalla), sp.GetRequiredService<IAuditoriaRegistro>()));
            }
        }));

        using var scope = app.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
        return app;
    }

    private static HttpClient ClienteConRol(WebApplicationFactory<Program> app, string rol)
    {
        // El registro público no crea administradores ni empresas: el token lo emite el servicio real de la app.
        using var scope = app.Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<ITokenService>()
            .Emitir(new UsuarioDto(Guid.NewGuid(), $"{rol.ToLowerInvariant()}-ficticio@example.com", rol, "Usuario Ficticio"));
        var cliente = app.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return cliente;
    }

    private static async Task SembrarAsync(WebApplicationFactory<Program> app, params (string Resultado, DateTime Fecha, int DuracionMs)[] filas)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        foreach (var (resultado, fecha, duracion) in filas)
            db.SolicitudesIA.Add(SolicitudIA.Registrar(Guid.NewGuid(), Guid.NewGuid(), "InformePerfil", fecha, resultado, "modelo-ficticio", duracion));
        await db.SaveChangesAsync();
    }

    /// <summary>Evaluación FICTICIA asignada, respondida y enviada: queda Corregida.</summary>
    private static async Task<EscenarioValidez.Escenario> EvaluacionCorregidaAsync(WebApplicationFactory<Program> app)
    {
        var e = await EscenarioValidez.AsignarAsync(app.CreateClient);
        await EscenarioValidez.ResponderTodoAsync(e);
        Assert.Equal(HttpStatusCode.OK, (await EscenarioValidez.EnviarAsync(e)).StatusCode);
        return e;
    }

    /// <summary>Proveedor que siempre falla con el resultado indicado, como lo clasificaría un adaptador real.</summary>
    private sealed class ProveedorQueFalla(string resultado) : IClienteIA
    {
        public Task<RespuestaClienteIA> GenerarAsync(SolicitudAnonimaIA solicitud, CancellationToken ct = default) =>
            throw new FalloProveedorIAException(resultado, "fallo simulado");
    }

    private sealed class FallaAlGuardarSolicitudIA : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<SolicitudIA>().Any(e => e.State == EntityState.Added))
                throw new DbUpdateException("Falla simulada al guardar SolicitudIA.");
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}
