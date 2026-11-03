using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using TestRH.Application.IA;

namespace TestRH.Api.Tests;

/// <summary>Reglas del módulo de IA verificadas por reflexión (IA-01, ADR 0007).</summary>
public static class ReglasArquitecturaIA
{
    /// <summary>Los adaptadores viven acá; solo este módulo puede conocerlos.</summary>
    public const string ModuloAdaptadores = "TestRH.Infrastructure.IA";

    private const BindingFlags Todo =
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    /// <summary>Toda implementación de <see cref="IClienteIA"/> que no sea el decorador.</summary>
    public static bool EsAdaptador(Type tipo) =>
        tipo is { IsClass: true, IsAbstract: false }
        && typeof(IClienteIA).IsAssignableFrom(tipo)
        && tipo != typeof(ClienteIAAnonimizador);

    /// <summary>Clases fuera del módulo que reciben o guardan un adaptador concreto.</summary>
    public static IReadOnlyList<string> DependenciasDeAdaptadores(IEnumerable<Assembly> ensamblados) =>
        ensamblados
            .SelectMany(e => e.GetTypes())
            .Where(t => !(t.Namespace ?? "").StartsWith(ModuloAdaptadores, StringComparison.Ordinal))
            .SelectMany(t => Dependencias(t).Where(EsAdaptador).Select(d => $"{t.FullName} -> {d.FullName}"))
            .Distinct()
            .ToList();

    /// <summary>Registros que exponen un adaptador, sea como servicio o como implementación.</summary>
    public static IReadOnlyList<string> RegistrosQueExponenAdaptadores(IEnumerable<ServiceDescriptor> registros) =>
        registros
            .Where(r => EsAdaptador(r.ServiceType)
                || (!r.IsKeyedService && r.ImplementationType is { } impl && EsAdaptador(impl))
                || (!r.IsKeyedService && r.ImplementationInstance is { } inst && EsAdaptador(inst.GetType())))
            .Select(r => r.ToString())
            .ToList();

    private static IEnumerable<Type> Dependencias(Type tipo) =>
        tipo.GetConstructors(Todo).SelectMany(c => c.GetParameters()).Select(p => p.ParameterType)
            .Concat(tipo.GetFields(Todo).Select(f => f.FieldType))
            .Concat(tipo.GetProperties(Todo).Select(p => p.PropertyType));
}
