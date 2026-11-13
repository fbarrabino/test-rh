using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using TestRH.Api.Controllers;

namespace TestRH.Api.Tests;

/// <summary>RNF-01: ningún endpoint queda abierto por omisión; solo registro y login son anónimos.</summary>
public class AutorizacionControladoresTests
{
    [Fact]
    public void Toda_accion_exige_autorizacion_salvo_registro_y_login()
    {
        var abiertas = new List<string>();
        foreach (var tipo in typeof(AuthController).Assembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract))
        foreach (var m in tipo.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                     .Where(m => m.GetCustomAttributes().Any(a => a is HttpMethodAttribute)))
        {
            var anonima = m.GetCustomAttribute<AllowAnonymousAttribute>() is not null || tipo.GetCustomAttribute<AllowAnonymousAttribute>() is not null;
            var protegida = m.GetCustomAttribute<AuthorizeAttribute>() is not null || tipo.GetCustomAttribute<AuthorizeAttribute>() is not null;
            if (anonima || !protegida) abiertas.Add($"{tipo.Name}.{m.Name}");
        }
        Assert.Equal(["AuthController.Login", "AuthController.Registrar"], abiertas.Order().ToArray());
    }
}
