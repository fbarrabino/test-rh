namespace TestRH.Domain;

/// <summary>Roles de usuario del sistema (RF-01).</summary>
public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Empresa = "Empresa";
    public const string Reclutador = "Reclutador";
    public const string Candidato = "Candidato";

    public static readonly IReadOnlyList<string> Todos = [Administrador, Empresa, Reclutador, Candidato];
}

/// <summary>Roles internos de un reclutador dentro de su empresa.</summary>
public static class RolesEnEmpresa
{
    public const string Dueno = "Dueno";
    public const string Coordinador = "Coordinador";
    public const string Reclutador = "Reclutador";

    public static readonly IReadOnlyList<string> Todos = [Dueno, Coordinador, Reclutador];

    public static bool EsValido(string? rol) =>
        !string.IsNullOrWhiteSpace(rol)
        && Todos.Contains(rol.Trim(), StringComparer.OrdinalIgnoreCase);

    public static string Normalizar(string? rol)
    {
        if (string.IsNullOrWhiteSpace(rol)) return Reclutador;
        var limpio = rol.Trim();
        return Todos.FirstOrDefault(r => string.Equals(r, limpio, StringComparison.OrdinalIgnoreCase)) ?? Reclutador;
    }

    public static bool PuedeGestionarEquipo(string? rol) =>
        string.Equals(rol, Dueno, StringComparison.OrdinalIgnoreCase)
        || string.Equals(rol, Coordinador, StringComparison.OrdinalIgnoreCase);

    public static bool EsDueno(string? rol) =>
        string.Equals(rol, Dueno, StringComparison.OrdinalIgnoreCase);
}

/// <summary>Políticas de autorización por capacidades combinadas de rol y rol interno en empresa.</summary>
public static class PoliticasAutorizacion
{
    public const string GestionEquipoEmpresa = "GestionEquipoEmpresa";
}
