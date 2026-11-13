using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TestRH.Application.Auditoria;
using TestRH.Application.IA;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Infrastructure.IA;

public static class RegistroClienteIA
{
    /// <summary>
    /// Módulo de IA completo según la sección "IA": adaptador elegido por configuración (RNF-09) detrás del decorador,
    /// más las implementaciones provisorias de los contratos que todavía no existen.
    /// </summary>
    public static IServiceCollection AgregarIA(this IServiceCollection services, IConfiguration config)
    {
        var seccion = config.GetSection(OpcionesIA.Seccion);
        var opciones = seccion.Get<OpcionesIA>() ?? new OpcionesIA();
        services.AddOptions<OpcionesIA>().Bind(seccion);
        services.AddHttpClient(ClienteIAGemini.NombreHttpClient);

        // Guardarraíl: base fija del código más los términos y patrones de "IA:Guardarrail" (solo agregan).
        services.AddOptions<OpcionesGuardarrailIA>()
            .Bind(config.GetSection(OpcionesGuardarrailIA.Seccion))
            .Validate(GuardarrailContenidoIA.PatronesValidos, "IA:Guardarrail tiene un patrón que no es una expresión regular válida.")
            .ValidateOnStart();
        services.AddSingleton(sp => new GuardarrailContenidoIA(sp.GetRequiredService<IOptions<OpcionesGuardarrailIA>>().Value));

        switch (opciones.Proveedor)
        {
            case OpcionesIA.ProveedorGemini when !string.IsNullOrWhiteSpace(opciones.Gemini.ApiKey):
                services.AgregarClienteIA<ClienteIAGemini>();
                break;
            case OpcionesIA.ProveedorGemini: // sin clave: el sistema arranca igual, con el Fake (ADR 0007)
            case OpcionesIA.ProveedorFake:
                services.AgregarClienteIA<ClienteIAFake>();
                break;
            default:
                throw new InvalidOperationException(
                    $"IA:Proveedor '{opciones.Proveedor}' no existe. Valores: {OpcionesIA.ProveedorGemini}, {OpcionesIA.ProveedorFake}.");
        }

        services.TryAddScoped<IPerfilCalculadoLectura, PerfilCalculadoProvisorio>();
        services.TryAddScoped<IPostulacionLectura, PostulacionLecturaProvisoria>();
        services.TryAddScoped<ICandidatoDelUsuarioLectura, CandidatoDelUsuarioProvisorio>();
        services.TryAddScoped<IAuditoriaRegistro, AuditoriaProvisoria>();
        services.AddScoped<IInformeIARepositorio, InformeIARepositorio>();
        services.AddScoped<SolicitudIARepositorio>();
        services.AddScoped<IRegistroSolicitudesIA>(sp => sp.GetRequiredService<SolicitudIARepositorio>());
        services.AddScoped<ISolicitudesIALectura>(sp => sp.GetRequiredService<SolicitudIARepositorio>());
        services.AddScoped<IReporteDevolutivoRepositorio, ReporteDevolutivoRepositorio>();
        return services;
    }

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
