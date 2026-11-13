using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using TestRH.Domain;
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

            // D-07: solo el Administrador escribe el catálogo. Para no reescribir cada escenario, el reclutador de prueba
            // actúa como administrador en esas escrituras, salvo que envíe la cabecera NoElevar (test de D-07).
            services.AddHttpContextAccessor();
            services.AddTransient<IClaimsTransformation, ElevarEnCatalogo>();

            using var scope = services.BuildServiceProvider().CreateScope();
            scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated(); // aplica los roles de HasData
        });
    }
}

/// <summary>Solo tests: eleva a Administrador al reclutador en escrituras de catálogo (ver TestRHFactory).</summary>
internal sealed class ElevarEnCatalogo(IHttpContextAccessor accesor) : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        var req = accesor.HttpContext?.Request;
        if (req is null || HttpMethods.IsGet(req.Method) || req.Headers.ContainsKey("NoElevar")
            || !principal.IsInRole(Roles.Reclutador)
            || !(req.Path.StartsWithSegments("/api/instrumentos") || req.Path.StartsWithSegments("/api/baterias")))
            return Task.FromResult(principal);

        var clon = principal.Clone();
        var identidad = (ClaimsIdentity)clon.Identity!;
        identidad.AddClaim(new Claim(identidad.RoleClaimType, Roles.Administrador));
        return Task.FromResult(clon);
    }
}
