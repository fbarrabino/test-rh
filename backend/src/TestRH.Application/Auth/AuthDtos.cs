using System.ComponentModel.DataAnnotations;
using TestRH.Domain;

namespace TestRH.Application.Auth;

public sealed record RegistroRequest(
    [Required(ErrorMessage = "El nombre es obligatorio."), MaxLength(100)] string Nombre,
    [Required(ErrorMessage = "El apellido es obligatorio."), MaxLength(100)] string Apellido,
    [Required(ErrorMessage = "El correo es obligatorio."), EmailAddress(ErrorMessage = "El correo no es válido."), MaxLength(256)] string Email,
    [Required(ErrorMessage = "La contraseña es obligatoria."), MaxLength(128)] string Password,
    bool AceptaTerminos,
    string? Rol = null,
    [MaxLength(200)] string? RazonSocial = null,
    [MaxLength(20)] string? Cuit = null,
    [MaxLength(40)] string? CodigoInvitacion = null);

public sealed record LoginRequest(
    [Required(ErrorMessage = "El correo es obligatorio."), EmailAddress(ErrorMessage = "El correo no es válido.")] string Email,
    [Required(ErrorMessage = "La contraseña es obligatoria.")] string Password);

public sealed record InvitacionUsuarioDto(
    Guid Id,
    Guid EmpresaId,
    string EmpresaRazonSocial,
    string Codigo,
    DateTime FechaExpiracionUtc,
    string RolEnEmpresa = RolesEnEmpresa.Reclutador);

public sealed record UsuarioDto(
    Guid Id,
    string Email,
    string Rol,
    string? Nombre,
    Guid? EmpresaId = null,
    Guid? ReclutadorId = null,
    Guid? CandidatoId = null,
    IReadOnlyList<InvitacionUsuarioDto>? InvitacionesPendientes = null,
    string? RolEnEmpresa = null);

public sealed record AuthResponse(string Token, DateTime ExpiraEn, UsuarioDto Usuario);

public sealed record TokenEmitido(string Token, DateTime ExpiraEn);

public sealed record ResultadoCreacion(UsuarioDto? Usuario, IReadOnlyList<string> Errores);

public sealed record ResultadoRegistro(AuthResponse? Respuesta, IReadOnlyList<string> Errores)
{
    public bool Exito => Respuesta is not null;

    public static ResultadoRegistro Ok(AuthResponse respuesta) => new(respuesta, []);
    public static ResultadoRegistro Fallo(IReadOnlyList<string> errores) => new(null, errores);
}
