namespace TestRH.Application.Auth;

/// <summary>Cuentas de usuario. La implementa Infrastructure sobre ASP.NET Core Identity.</summary>
public interface IIdentidadService
{
    /// <summary>Crea el usuario con rol Candidato y su fila de Candidato en una sola transacción.</summary>
    Task<ResultadoCreacion> RegistrarCandidatoAsync(string email, string password, string nombre, string apellido, CancellationToken ct);

    /// <summary>Crea el usuario con rol Reclutador y registra su nombre en la identidad.</summary>
    Task<ResultadoCreacion> RegistrarReclutadorAsync(string email, string password, string nombre, string apellido, CancellationToken ct);

    /// <summary>Crea el usuario con rol Reclutador, lo vincula a la empresa indicada por la invitación y marca la invitación como aceptada.</summary>
    Task<ResultadoCreacion> RegistrarReclutadorPorInvitacionAsync(
        string email, string password, string nombre, string apellido, string codigoInvitacion, CancellationToken ct) =>
        Task.FromResult(new ResultadoCreacion(null, ["El registro por invitación no está disponible."]));

    /// <summary>Crea la cuenta con rol Empresa y su empresa activa asociada en una sola transacción.</summary>
    Task<ResultadoCreacion> RegistrarEmpresaAsync(
        string email, string password, string nombre, string apellido, string razonSocial, string cuitNormalizado, CancellationToken ct) =>
        Task.FromResult(new ResultadoCreacion(null, ["El registro de empresa no está disponible."]));

    /// <summary>Registra un reclutador como Dueño de su propia empresa activa en una transacción atómica.</summary>
    Task<ResultadoCreacion> RegistrarReclutadorConEmpresaAsync(
        string email, string password, string nombre, string apellido, string razonSocial, string cuitNormalizado, CancellationToken ct) =>
        Task.FromResult(new ResultadoCreacion(null, ["El registro de empresa no está disponible."]));

    /// <summary>Crea una cuenta de acceso con el rol indicado (usado en altas de Gestión: Empresa, Reclutador, Candidato).</summary>
    Task<ResultadoCreacion> CrearCuentaConRolAsync(string email, string password, string rol, CancellationToken ct);

    /// <summary>Devuelve el usuario si las credenciales son válidas; null si no (o si la cuenta está bloqueada).</summary>
    Task<UsuarioDto?> ValidarCredencialesAsync(string email, string password, CancellationToken ct);

    Task<UsuarioDto?> ObtenerAsync(Guid usuarioId, CancellationToken ct);
}

public interface ITokenService
{
    TokenEmitido Emitir(UsuarioDto usuario);
}

/// <summary>Registro de JTIs revocados al cerrar sesión hasta su vencimiento natural (H-02 / #39).</summary>
public interface IRegistroTokensRevocados
{
    void Revocar(string jti, DateTime expiraUtc);
    bool EstaRevocado(string jti);
}

/// <summary>
/// Contrato C-1 (GES-01): expone la identidad y el alcance organizacional del usuario autenticado actual.
/// </summary>
public interface ICurrentUser
{
    Guid? UsuarioId { get; }
    string? Rol { get; }
    string? RolEnEmpresa => null;
    Guid? EmpresaId { get; }
    Guid? ReclutadorId { get; }
    Guid? CandidatoId { get; }
    bool EstaAutenticado { get; }
}
