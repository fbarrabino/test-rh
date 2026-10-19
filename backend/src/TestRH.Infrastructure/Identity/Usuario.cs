using Microsoft.AspNetCore.Identity;

namespace TestRH.Infrastructure.Identity;

/// <summary>
/// Cuenta de acceso (tabla gestion.Usuario). Identity guarda el hash con sal de la contraseña (RNF-01).
/// El rol se resuelve con las tablas de roles de Identity.
/// </summary>
public class Usuario : IdentityUser<Guid>;
