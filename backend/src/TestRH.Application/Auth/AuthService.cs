using TestRH.Domain;
using TestRH.Domain.Gestion;

namespace TestRH.Application.Auth;

/// <summary>Registro e inicio de sesión (RF-01).</summary>
public sealed class AuthService(IIdentidadService identidad, ITokenService tokens)
{
    public const string ErrorTerminos = "Debés aceptar los términos y la política de datos personales.";
    public const string ErrorRolNoPermitido = "El perfil seleccionado no es válido para el registro.";

    /// <summary>
    /// El registro público permite crear cuentas de Candidato, Reclutador (opcionalmente con invitación) o Empresa.
    /// </summary>
    public async Task<ResultadoRegistro> RegistrarAsync(RegistroRequest req, CancellationToken ct = default)
    {
        if (!req.AceptaTerminos) return ResultadoRegistro.Fallo([ErrorTerminos]);

        var rol = string.IsNullOrWhiteSpace(req.Rol) ? Roles.Candidato : req.Rol.Trim();
        if (rol != Roles.Candidato && rol != Roles.Reclutador && rol != Roles.Empresa)
            return ResultadoRegistro.Fallo([ErrorRolNoPermitido]);

        ResultadoCreacion creado;
        if (rol == Roles.Empresa)
        {
            if (string.IsNullOrWhiteSpace(req.RazonSocial))
                return ResultadoRegistro.Fallo(["La razón social de la empresa es obligatoria."]);

            string cuitNormalizado;
            try
            {
                cuitNormalizado = Empresa.ValidarYNormalizarCuit(req.Cuit ?? "");
            }
            catch (ArgumentException ex)
            {
                return ResultadoRegistro.Fallo([ex.Message]);
            }

            creado = await identidad.RegistrarEmpresaAsync(
                req.Email.Trim(),
                req.Password,
                req.Nombre.Trim(),
                req.Apellido.Trim(),
                req.RazonSocial.Trim(),
                cuitNormalizado,
                ct);
        }
        else if (rol == Roles.Reclutador)
        {
            var tieneInvitacion = !string.IsNullOrWhiteSpace(req.CodigoInvitacion);
            var tieneEmpresa = !string.IsNullOrWhiteSpace(req.RazonSocial) || !string.IsNullOrWhiteSpace(req.Cuit);

            if (tieneInvitacion && tieneEmpresa)
            {
                return ResultadoRegistro.Fallo(["Elegí entre unirte con un código de invitación o crear tu propia empresa."]);
            }

            if (tieneEmpresa)
            {
                if (string.IsNullOrWhiteSpace(req.RazonSocial))
                    return ResultadoRegistro.Fallo(["La razón social de la empresa es obligatoria."]);

                string cuitNormalizado;
                try
                {
                    cuitNormalizado = Empresa.ValidarYNormalizarCuit(req.Cuit ?? "");
                }
                catch (ArgumentException ex)
                {
                    return ResultadoRegistro.Fallo([ex.Message]);
                }

                creado = await identidad.RegistrarReclutadorConEmpresaAsync(
                    req.Email.Trim(),
                    req.Password,
                    req.Nombre.Trim(),
                    req.Apellido.Trim(),
                    req.RazonSocial.Trim(),
                    cuitNormalizado,
                    ct);
            }
            else if (tieneInvitacion)
            {
                creado = await identidad.RegistrarReclutadorPorInvitacionAsync(
                    req.Email.Trim(), req.Password, req.Nombre.Trim(), req.Apellido.Trim(), req.CodigoInvitacion!.Trim(), ct);
            }
            else
            {
                creado = await identidad.RegistrarReclutadorAsync(
                    req.Email.Trim(), req.Password, req.Nombre.Trim(), req.Apellido.Trim(), ct);
            }
        }
        else
        {
            creado = await identidad.RegistrarCandidatoAsync(
                req.Email.Trim(), req.Password, req.Nombre.Trim(), req.Apellido.Trim(), ct);
        }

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
