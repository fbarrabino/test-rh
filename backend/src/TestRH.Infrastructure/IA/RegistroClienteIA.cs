using Microsoft.Extensions.DependencyInjection;
using TestRH.Application.Auditoria;
using TestRH.Application.IA;

namespace TestRH.Infrastructure.IA;

public static class RegistroClienteIA
{
    /// <summary>
    /// Registra <see cref="IClienteIA"/> como el decorador de anonimización envolviendo a <typeparamref name="TAdaptador"/>.
    /// El adaptador no se registra: solo se construye adentro del decorador, así no hay ruta al proveedor que no pase por él.
    /// </summary>
    public static IServiceCollection AgregarClienteIA<TAdaptador>(this IServiceCollection services)
        where TAdaptador : class, IClienteIA
    {
        services.AddScoped<IClienteIA>(sp => new ClienteIAAnonimizador(
            ActivatorUtilities.CreateInstance<TAdaptador>(sp),
            sp.GetRequiredService<IAuditoriaRegistro>()));
        return services;
    }
}
