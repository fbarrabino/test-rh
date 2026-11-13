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

        var existente = await usuarios.FindByEmailAsync(email);
        if (existente is not null)
        {
            if (!await usuarios.IsInRoleAsync(existente, Roles.Administrador))
                await usuarios.AddToRoleAsync(existente, Roles.Administrador);
            return;
        }

        var admin = new Usuario { UserName = email, Email = email, EmailConfirmed = true };
        var res = await usuarios.CreateAsync(admin, password);
        if (!res.Succeeded)
        {
            log.LogWarning("No se pudo crear el administrador inicial configurado: {Errores}",
                string.Join("; ", res.Errors.Select(e => e.Description)));
            return;
        }

        await usuarios.AddToRoleAsync(admin, Roles.Administrador);
        log.LogInformation("Cuenta de Administrador inicial asegurada desde configuración.");
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
