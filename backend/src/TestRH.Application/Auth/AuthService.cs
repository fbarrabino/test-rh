using TestRH.Domain;

namespace TestRH.Application.Auth;

/// <summary>Registro e inicio de sesión (RF-01).</summary>
public sealed class AuthService(IIdentidadService identidad, ITokenService tokens)
{
    public const string ErrorTerminos = "Debés aceptar los términos y la política de datos personales.";
    public const string ErrorRolNoPermitido = "El perfil seleccionado no es válido para el registro.";

    /// <summary>
    /// El registro público permite crear cuentas de Candidato o Reclutador.
    /// </summary>
    public async Task<ResultadoRegistro> RegistrarAsync(RegistroRequest req, CancellationToken ct = default)
    {
        if (!req.AceptaTerminos) return ResultadoRegistro.Fallo([ErrorTerminos]);

        var rol = string.IsNullOrWhiteSpace(req.Rol) ? Roles.Candidato : req.Rol.Trim();
        if (rol != Roles.Candidato && rol != Roles.Reclutador)
            return ResultadoRegistro.Fallo([ErrorRolNoPermitido]);

        var creado = rol == Roles.Reclutador
            ? await identidad.RegistrarReclutadorAsync(
                req.Email.Trim(), req.Password, req.Nombre.Trim(), req.Apellido.Trim(), ct)
            : await identidad.RegistrarCandidatoAsync(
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
