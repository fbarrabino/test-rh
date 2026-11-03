using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

/// <summary>API en memoria: EF Core InMemory en lugar de PostgreSQL y una clave JWT solo de prueba.</summary>
public sealed class TestRHFactory : WebApplicationFactory<Program>
{
    private readonly string baseDeDatos = $"testrh-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Key", "clave-solo-para-tests-de-integracion-0123456789");
        builder.UseSetting("IA:Proveedor", "Fake"); // nunca llamar a un proveedor real desde los tests

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o
                .UseInMemoryDatabase(baseDeDatos)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

            using var scope = services.BuildServiceProvider().CreateScope();
            scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated(); // aplica los roles de HasData
        });
    }
}
