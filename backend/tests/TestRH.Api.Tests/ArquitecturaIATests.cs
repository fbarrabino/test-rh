using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TestRH.Application.Auditoria;
using TestRH.Application.IA;
using TestRH.Domain;
using TestRH.Infrastructure.IA;

namespace TestRH.Api.Tests;

// Datos ficticios.
public class ArquitecturaIATests
{
    private static readonly System.Reflection.Assembly[] Produccion =
    [
        typeof(Program).Assembly, typeof(IClienteIA).Assembly, typeof(RegistroClienteIA).Assembly, typeof(Roles).Assembly,
    ];

    [Fact]
    public void Ninguna_clase_de_produccion_fuera_del_modulo_depende_de_un_adaptador_concreto() =>
        Assert.Empty(ReglasArquitecturaIA.DependenciasDeAdaptadores(Produccion));

    [Fact]
    public void La_regla_detecta_una_clase_que_depende_de_un_adaptador_concreto()
    {
        var violaciones = ReglasArquitecturaIA.DependenciasDeAdaptadores([typeof(ArquitecturaIATests).Assembly]);

        Assert.Contains(violaciones, v => v.Contains(nameof(ClaseQueViolaLaArquitecturaIA)));
    }

    [Fact]
    public void AgregarClienteIA_resuelve_la_interfaz_al_decorador_y_no_registra_el_adaptador()
    {
        var servicios = new ServiceCollection()
            .AddSingleton<IAuditoriaRegistro, AuditoriaNula>()
            .AgregarClienteIA<AdaptadorDePrueba>();

        Assert.Empty(ReglasArquitecturaIA.RegistrosQueExponenAdaptadores(servicios));
        using var proveedor = servicios.BuildServiceProvider();
        using var scope = proveedor.CreateScope();
        Assert.IsType<ClienteIAAnonimizador>(Assert.Single(scope.ServiceProvider.GetServices<IClienteIA>()));
        Assert.Null(scope.ServiceProvider.GetService<AdaptadorDePrueba>());
    }

    [Fact]
    public void La_regla_detecta_un_adaptador_registrado_sin_el_decorador()
    {
        var servicios = new ServiceCollection().AddScoped<IClienteIA, AdaptadorDePrueba>();

        Assert.NotEmpty(ReglasArquitecturaIA.RegistrosQueExponenAdaptadores(servicios));
    }

    [Fact]
    public void En_la_API_ningun_registro_expone_un_adaptador_y_todo_IClienteIA_es_el_decorador()
    {
        List<ServiceDescriptor> registros = [];
        using var api = new TestRHFactory().WithWebHostBuilder(b => b.ConfigureTestServices(s => registros.AddRange(s)));
        using var scope = api.Services.CreateScope();

        Assert.NotEmpty(registros);
        Assert.Empty(ReglasArquitecturaIA.RegistrosQueExponenAdaptadores(registros));
        Assert.All(scope.ServiceProvider.GetServices<IClienteIA>(), c => Assert.IsType<ClienteIAAnonimizador>(c));
    }
}

public sealed class AdaptadorDePrueba : IClienteIA
{
    public Task<RespuestaClienteIA> GenerarAsync(SolicitudAnonimaIA solicitud, CancellationToken ct = default) =>
        Task.FromResult(new RespuestaClienteIA("FICTICIO", "modelo-ficticio"));
}

/// <summary>Viola la regla a propósito: depende del adaptador sin pasar por el decorador.</summary>
public sealed class ClaseQueViolaLaArquitecturaIA(AdaptadorDePrueba adaptador)
{
    public AdaptadorDePrueba Adaptador { get; } = adaptador;
}

internal sealed class AuditoriaNula : IAuditoriaRegistro
{
    public Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default) =>
        Task.CompletedTask;
}
