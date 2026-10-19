namespace TestRH.Application.Auth;

/// <summary>Registro e inicio de sesión (RF-01).</summary>
public sealed class AuthService(IIdentidadService identidad, ITokenService tokens)
{
    public const string ErrorTerminos = "Debés aceptar los términos y la política de datos personales.";

    /// <summary>
    /// El registro público crea cuentas de Candidato. Las cuentas de Empresa, Reclutador y Administrador
    /// las da de alta otro actor (RF-02).
    /// </summary>
    public async Task<ResultadoRegistro> RegistrarAsync(RegistroRequest req, CancellationToken ct = default)
    {
        if (!req.AceptaTerminos) return ResultadoRegistro.Fallo([ErrorTerminos]);

        var creado = await identidad.RegistrarCandidatoAsync(
            req.Email.Trim(), req.Password, req.Nombre.Trim(), req.Apellido.Trim(), ct);

        return creado.Usuario is null
            ? ResultadoRegistro.Fallo(creado.Errores)
            : ResultadoRegistro.Ok(ConToken(creado.Usuario));
    }

    /// <summary>Null ante credenciales inválidas o cuenta bloqueada, sin distinguir el motivo.</summary>
    public async Task<AuthResponse?> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var usuario = await identidad.ValidarCredencialesAsync(req.Email.Trim(), req.Password, ct);
        return usuario is null ? null : ConToken(usuario);
    }

    public Task<UsuarioDto?> ObtenerUsuarioAsync(Guid usuarioId, CancellationToken ct = default) =>
        identidad.ObtenerAsync(usuarioId, ct);

    private AuthResponse ConToken(UsuarioDto usuario)
    {
        var token = tokens.Emitir(usuario);
        return new AuthResponse(token.Token, token.ExpiraEn, usuario);
    }
}
