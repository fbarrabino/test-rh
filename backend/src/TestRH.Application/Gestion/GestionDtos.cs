using TestRH.Domain;

namespace TestRH.Application.Gestion;

public sealed record PaginadoDto<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Page,
    int PageSize);

public sealed record EmpresaDto(
    Guid Id,
    string RazonSocial,
    string Cuit,
    bool Activa,
    DateTime FechaAlta,
    Guid? UsuarioId = null);

public sealed record GuardarEmpresaRequest(
    string RazonSocial,
    string Cuit,
    string? EmailCuenta = null,
    string? PasswordCuenta = null);

public sealed record CambiarEstadoEmpresaRequest(bool Activa);

public sealed record ReclutadorDto(
    Guid Id,
    Guid EmpresaId,
    string EmpresaRazonSocial,
    string Nombre,
    string Apellido,
    string Email,
    bool Activo,
    string RolEnEmpresa = RolesEnEmpresa.Reclutador);

public sealed record CrearReclutadorRequest(
    Guid? EmpresaId,
    string Nombre,
    string Apellido,
    string Email,
    string Password,
    string? RolEnEmpresa = null);

public sealed record EditarReclutadorRequest(
    string Nombre,
    string Apellido,
    string? RolEnEmpresa = null);

public sealed record CambiarEstadoReclutadorRequest(bool Activo);

public sealed record CambiarRolReclutadorRequest(string RolEnEmpresa);

public sealed record ReclutadorIndependienteDto(
    Guid UsuarioId,
    string Email,
    string Nombre,
    string Apellido);

public sealed record VincularReclutadorRequest(
    Guid UsuarioId,
    Guid EmpresaId,
    string? RolEnEmpresa = null);

public sealed record UsuarioReclutadorParaVincular(
    Guid UsuarioId,
    string Email,
    string Nombre,
    string Apellido,
    bool YaTieneReclutador,
    bool Bloqueado);

public sealed record InvitacionReclutadorDto(
    Guid Id,
    Guid EmpresaId,
    string EmpresaRazonSocial,
    string Email,
    string? NombreSugerido,
    string? ApellidoSugerido,
    string Codigo,
    string Estado,
    DateTime FechaCreacionUtc,
    DateTime FechaExpiracionUtc,
    string RolEnEmpresa = RolesEnEmpresa.Reclutador);

public sealed record CrearInvitacionReclutadorRequest(
    Guid? EmpresaId,
    string Email,
    string? Nombre = null,
    string? Apellido = null,
    string? RolEnEmpresa = null);

public sealed record AceptarInvitacionRequest(string Codigo);

public sealed record CandidatoDto(
    Guid Id,
    Guid UsuarioId,
    string Email,
    string? Nombre,
    string? Apellido,
    string? TipoDocumento,
    string? NumeroDocumento,
    string? Telefono,
    bool Anonimizado);

public sealed record CrearCandidatoRequest(
    string Nombre,
    string Apellido,
    string Email,
    string? Password = null,
    string? TipoDocumento = null,
    string? NumeroDocumento = null,
    string? Telefono = null,
    Guid? PuestoId = null);

public sealed record EditarCandidatoRequest(
    string Nombre,
    string Apellido,
    string? TipoDocumento = null,
    string? NumeroDocumento = null,
    string? Telefono = null);

public sealed record PuestoDto(
    Guid Id,
    Guid EmpresaId,
    string EmpresaRazonSocial,
    string Titulo,
    string Descripcion,
    bool Activo,
    int DimensionesPerfil);

public sealed record PuestoDimensionDto(
    string InstrumentoCodigo,
    string DimensionCodigo,
    decimal ValorMin,
    decimal ValorMax);

public sealed record CrearPuestoRequest(
    Guid? EmpresaId,
    string Titulo,
    string Descripcion);

public sealed record EditarPuestoRequest(
    string Titulo,
    string Descripcion);

public sealed record CambiarEstadoPuestoRequest(bool Activo);

public sealed record PostulacionDto(
    Guid Id,
    Guid PuestoId,
    string PuestoTitulo,
    Guid EmpresaId,
    string EmpresaRazonSocial,
    Guid CandidatoId,
    string CandidatoNombre,
    string CandidatoApellido,
    string CandidatoEmail,
    Guid ReclutadorId,
    string Estado,
    DateTime FechaAlta);

public sealed record CrearPostulacionRequest(
    Guid PuestoId,
    Guid CandidatoId,
    Guid? ReclutadorId = null);

public sealed record CambiarEstadoPostulacionRequest(string Estado);

public sealed record ResultadoGestion<T>(
    T? Valor,
    IReadOnlyDictionary<string, string[]> Errores,
    bool NoEncontrado = false,
    bool Prohibido = false)
{
    public bool Exito => Valor is not null && !NoEncontrado && !Prohibido && Errores.Count == 0;

    public static ResultadoGestion<T> Ok(T valor) =>
        new(valor, new Dictionary<string, string[]>());

    public static ResultadoGestion<T> Fallo(string campo, string mensaje) =>
        new(default, new Dictionary<string, string[]> { [campo] = [mensaje] });

    public static ResultadoGestion<T> FalloMultiple(IReadOnlyDictionary<string, string[]> errores) =>
        new(default, errores);

    public static ResultadoGestion<T> RecursoNoEncontrado() =>
        new(default, new Dictionary<string, string[]>(), NoEncontrado: true);

    public static ResultadoGestion<T> AccesoProhibido() =>
        new(default, new Dictionary<string, string[]>(), Prohibido: true);
}
