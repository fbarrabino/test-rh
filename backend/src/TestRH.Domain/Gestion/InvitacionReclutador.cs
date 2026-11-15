namespace TestRH.Domain.Gestion;

/// <summary>Estados posibles de una invitación para sumar reclutadores a una empresa.</summary>
public static class EstadosInvitacion
{
    public const string Pendiente = "Pendiente";
    public const string Aceptada = "Aceptada";
    public const string Rechazada = "Rechazada";
    public const string Revocada = "Revocada";
    public const string Expirada = "Expirada";
}

/// <summary>
/// Invitación emitida por una empresa (o administrador) para incorporar un reclutador por código o enlace
/// (esquema <c>gestion</c>, RF-02, RNF-01).
/// </summary>
public sealed class InvitacionReclutador
{
    private InvitacionReclutador() { }

    public Guid Id { get; private set; }
    public Guid EmpresaId { get; private set; }
    public string Email { get; private set; } = "";
    public string? NombreSugerido { get; private set; }
    public string? ApellidoSugerido { get; private set; }
    public string Codigo { get; private set; } = "";
    public string RolEnEmpresa { get; private set; } = RolesEnEmpresa.Reclutador;
    public string Estado { get; private set; } = EstadosInvitacion.Pendiente;
    public DateTime FechaCreacionUtc { get; private set; }
    public DateTime FechaExpiracionUtc { get; private set; }
    public DateTime? FechaResolucionUtc { get; private set; }
    public Guid? ReclutadorIdResultante { get; private set; }

    public static InvitacionReclutador Crear(
        Guid empresaId,
        string email,
        string? nombreSugerido,
        string? apellidoSugerido,
        DateTime ahoraUtc,
        string? codigo = null,
        int diasValidez = 14,
        Guid? id = null,
        string? rolEnEmpresa = null)
    {
        if (empresaId == Guid.Empty)
            throw new ArgumentException("La empresa es obligatoria.", nameof(empresaId));
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("El correo es obligatorio.", nameof(email));
        if (diasValidez <= 0)
            throw new ArgumentOutOfRangeException(nameof(diasValidez), "La vigencia debe ser positiva.");
        if (!string.IsNullOrWhiteSpace(rolEnEmpresa) && !RolesEnEmpresa.EsValido(rolEnEmpresa))
            throw new ArgumentException("El rol en la empresa no es válido.", nameof(rolEnEmpresa));

        var codigoFinal = string.IsNullOrWhiteSpace(codigo)
            ? GenerarCodigo()
            : NormalizarCodigo(codigo);

        return new InvitacionReclutador
        {
            Id = id ?? Guid.NewGuid(),
            EmpresaId = empresaId,
            Email = email.Trim().ToLowerInvariant(),
            NombreSugerido = string.IsNullOrWhiteSpace(nombreSugerido) ? null : nombreSugerido.Trim(),
            ApellidoSugerido = string.IsNullOrWhiteSpace(apellidoSugerido) ? null : apellidoSugerido.Trim(),
            Codigo = codigoFinal,
            RolEnEmpresa = RolesEnEmpresa.Normalizar(rolEnEmpresa),
            Estado = EstadosInvitacion.Pendiente,
            FechaCreacionUtc = ahoraUtc,
            FechaExpiracionUtc = ahoraUtc.AddDays(diasValidez),
        };
    }

    public static string NormalizarCodigo(string codigo) =>
        string.IsNullOrWhiteSpace(codigo) ? "" : codigo.Trim().ToUpperInvariant();

    public static string GenerarCodigo() =>
        $"INV-{Guid.NewGuid():N}"[..12].ToUpperInvariant();

    public string CalcularEstadoEfectivo(DateTime ahoraUtc) =>
        Estado == EstadosInvitacion.Pendiente && FechaExpiracionUtc <= ahoraUtc
            ? EstadosInvitacion.Expirada
            : Estado;

    public bool EstaVigente(DateTime ahoraUtc) =>
        Estado == EstadosInvitacion.Pendiente && FechaExpiracionUtc > ahoraUtc;

    public bool CorrespondeACorreo(string email) =>
        !string.IsNullOrWhiteSpace(email)
        && string.Equals(Email, email.Trim(), StringComparison.OrdinalIgnoreCase);

    public void Aceptar(Guid reclutadorId, DateTime ahoraUtc)
    {
        if (reclutadorId == Guid.Empty)
            throw new ArgumentException("El identificador del reclutador es obligatorio.", nameof(reclutadorId));
        if (Estado != EstadosInvitacion.Pendiente)
            throw new InvalidOperationException("Solo se puede aceptar una invitación pendiente.");
        if (FechaExpiracionUtc <= ahoraUtc)
            throw new InvalidOperationException("La invitación venció.");

        Estado = EstadosInvitacion.Aceptada;
        FechaResolucionUtc = ahoraUtc;
        ReclutadorIdResultante = reclutadorId;
    }

    public void Rechazar(DateTime ahoraUtc)
    {
        if (Estado != EstadosInvitacion.Pendiente)
            throw new InvalidOperationException("Solo se puede rechazar una invitación pendiente.");

        Estado = EstadosInvitacion.Rechazada;
        FechaResolucionUtc = ahoraUtc;
    }

    public void Revocar(DateTime ahoraUtc)
    {
        if (Estado != EstadosInvitacion.Pendiente)
            throw new InvalidOperationException("Solo se puede revocar una invitación pendiente.");

        Estado = EstadosInvitacion.Revocada;
        FechaResolucionUtc = ahoraUtc;
    }
}
