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
