using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TestRH.Domain;
using TestRH.Infrastructure.Identity;

namespace TestRH.Infrastructure.Auth;

/// <summary>
/// Configuración opcional para sembrar la cuenta de Administrador inicial desde user-secrets o variables de entorno (RNF-10).
/// Nunca se guardan contraseñas en código ni en appsettings versionados.
/// </summary>
public sealed class AdminInicialOptions
{
    public const string Seccion = "AdminInicial";

    public string? Email { get; set; }
    public string? Password { get; set; }
}

public sealed class AdminInicialSeeder(
    IServiceScopeFactory scopes,
    IOptions<AdminInicialOptions> opciones,
    ILogger<AdminInicialSeeder> log) : IHostedService
{
    public async Task StartAsync(CancellationToken ct)
    {
        var email = opciones.Value.Email?.Trim();
        var password = opciones.Value.Password;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return;

        using var scope = scopes.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

        if (!await roles.RoleExistsAsync(Roles.Administrador))
        {
            await roles.CreateAsync(new IdentityRole<Guid>(Roles.Administrador));
        }

        await SeederUsuariosHelper.AsegurarUsuarioAsync(
            usuarios, email, Roles.Administrador, password, log);
        log.LogInformation("Cuenta de Administrador inicial asegurada desde configuración.");
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
