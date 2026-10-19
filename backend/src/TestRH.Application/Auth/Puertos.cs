namespace TestRH.Application.Auth;

/// <summary>Cuentas de usuario. La implementa Infrastructure sobre ASP.NET Core Identity.</summary>
public interface IIdentidadService
{
    /// <summary>Crea el usuario con rol Candidato y su fila de Candidato en una sola transacción.</summary>
    Task<ResultadoCreacion> RegistrarCandidatoAsync(string email, string password, string nombre, string apellido, CancellationToken ct);

    /// <summary>Crea el usuario con rol Reclutador y registra su nombre en la identidad.</summary>
    Task<ResultadoCreacion> RegistrarReclutadorAsync(string email, string password, string nombre, string apellido, CancellationToken ct);

    /// <summary>Devuelve el usuario si las credenciales son válidas; null si no (o si la cuenta está bloqueada).</summary>
    Task<UsuarioDto?> ValidarCredencialesAsync(string email, string password, CancellationToken ct);

    Task<UsuarioDto?> ObtenerAsync(Guid usuarioId, CancellationToken ct);
}

public interface ITokenService
{
    TokenEmitido Emitir(UsuarioDto usuario);
}
