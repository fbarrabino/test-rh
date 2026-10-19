using Microsoft.AspNetCore.Identity;

namespace TestRH.Infrastructure.Identity;

/// <summary>Mensajes de Identity en castellano para los errores que ve el usuario al registrarse.</summary>
public sealed class IdentityErrorDescriberEs : IdentityErrorDescriber
{
    public const string CorreoDuplicado = "Ya existe una cuenta con ese correo.";

    // El nombre de usuario es el correo: ambos duplicados muestran el mismo mensaje.
    public override IdentityError DuplicateEmail(string email) => new() { Code = nameof(DuplicateEmail), Description = CorreoDuplicado };
    public override IdentityError DuplicateUserName(string userName) => new() { Code = nameof(DuplicateUserName), Description = CorreoDuplicado };
    public override IdentityError InvalidEmail(string? email) => new() { Code = nameof(InvalidEmail), Description = "El correo no es válido." };
    public override IdentityError InvalidUserName(string? userName) => new() { Code = nameof(InvalidUserName), Description = "El correo no es válido." };
    public override IdentityError PasswordTooShort(int length) => new() { Code = nameof(PasswordTooShort), Description = $"La contraseña debe tener al menos {length} caracteres." };
    public override IdentityError PasswordRequiresDigit() => new() { Code = nameof(PasswordRequiresDigit), Description = "La contraseña debe incluir al menos un número." };
    public override IdentityError PasswordRequiresLower() => new() { Code = nameof(PasswordRequiresLower), Description = "La contraseña debe incluir al menos una minúscula." };
    public override IdentityError PasswordRequiresUpper() => new() { Code = nameof(PasswordRequiresUpper), Description = "La contraseña debe incluir al menos una mayúscula." };
    public override IdentityError PasswordRequiresNonAlphanumeric() => new() { Code = nameof(PasswordRequiresNonAlphanumeric), Description = "La contraseña debe incluir al menos un símbolo." };
}
