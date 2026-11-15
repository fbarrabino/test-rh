using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.JsonWebTokens;
using TestRH.Application.Auth;

namespace TestRH.Infrastructure.Auth;

/// <summary>
/// Implementación del contrato C-1 (<see cref="ICurrentUser"/>) que resuelve los claims del usuario autenticado
/// desde el contexto HTTP actual.
/// </summary>
public sealed class CurrentUser(IHttpContextAccessor http) : ICurrentUser
{
    private ClaimsPrincipal? Principal => http.HttpContext?.User;

    public Guid? UsuarioId => LeerGuid(JwtRegisteredClaimNames.Sub) ?? LeerGuid(ClaimTypes.NameIdentifier);

    public string? Rol => Principal?.FindFirst(JwtTokenService.ClaimRol)?.Value
        ?? Principal?.FindFirst(ClaimTypes.Role)?.Value;

    public string? RolEnEmpresa => Principal?.FindFirst(JwtTokenService.ClaimRolEnEmpresa)?.Value;

    public Guid? EmpresaId => LeerGuid(JwtTokenService.ClaimEmpresaId);

    public Guid? ReclutadorId => LeerGuid(JwtTokenService.ClaimReclutadorId);

    public Guid? CandidatoId => LeerGuid(JwtTokenService.ClaimCandidatoId);

    public bool EstaAutenticado => Principal?.Identity?.IsAuthenticated == true && UsuarioId is not null;

    private Guid? LeerGuid(string claimType) =>
        Guid.TryParse(Principal?.FindFirst(claimType)?.Value, out var id) ? id : null;
}
