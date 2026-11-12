namespace TestRH.Domain.Gestion;

/// <summary>
/// Datos de identificación de la persona evaluada. Es la única entidad que los contiene (ADR 0001)
/// y se anonimiza en lugar de borrarse (ADR 0004).
/// </summary>
public class Candidato
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string? Nombre { get; private set; }
    public string? Apellido { get; private set; }
    public string? TipoDocumento { get; private set; }
    public string? NumeroDocumento { get; private set; }
    public string? Telefono { get; private set; }
    public bool Anonimizado { get; private set; }
    public DateTime? FechaAnonimizacion { get; private set; }

    private Candidato() { }

    public static Candidato Registrar(Guid usuarioId, string nombre, string apellido)
    {
        if (usuarioId == Guid.Empty) throw new ArgumentException("El usuario es obligatorio.", nameof(usuarioId));
        if (string.IsNullOrWhiteSpace(nombre)) throw new ArgumentException("El nombre es obligatorio.", nameof(nombre));
        if (string.IsNullOrWhiteSpace(apellido)) throw new ArgumentException("El apellido es obligatorio.", nameof(apellido));

        return new Candidato
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            Nombre = nombre.Trim(),
            Apellido = apellido.Trim(),
        };
    }

    public static Candidato RegistrarCompleto(
        Guid usuarioId,
        string nombre,
        string apellido,
        string? tipoDocumento = null,
        string? numeroDocumento = null,
        string? telefono = null)
    {
        var candidato = Registrar(usuarioId, nombre, apellido);
        candidato.AsignarDocumentoYTelefono(tipoDocumento, numeroDocumento, telefono);
        return candidato;
    }

    public void ActualizarDatos(
        string nombre,
        string apellido,
        string? tipoDocumento,
        string? numeroDocumento,
        string? telefono)
    {
        if (Anonimizado)
            throw new InvalidOperationException("No se pueden modificar los datos de un candidato anonimizado.");
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre es obligatorio.", nameof(nombre));
        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido es obligatorio.", nameof(apellido));

        Nombre = nombre.Trim();
        Apellido = apellido.Trim();
        AsignarDocumentoYTelefono(tipoDocumento, numeroDocumento, telefono);
    }

    public void Anonimizar(DateTime fechaAnonimizacionUtc)
    {
        Nombre = null;
        Apellido = null;
        TipoDocumento = null;
        NumeroDocumento = null;
        Telefono = null;
        Anonimizado = true;
        FechaAnonimizacion = fechaAnonimizacionUtc;
    }

    private void AsignarDocumentoYTelefono(string? tipoDocumento, string? numeroDocumento, string? telefono)
    {
        var tipo = string.IsNullOrWhiteSpace(tipoDocumento) ? null : tipoDocumento.Trim().ToUpperInvariant();
        var numero = string.IsNullOrWhiteSpace(numeroDocumento) ? null : numeroDocumento.Trim();

        if ((tipo is null) != (numero is null))
            throw new ArgumentException("El tipo y el número de documento deben informarse juntos.");

        TipoDocumento = tipo;
        NumeroDocumento = numero;
        Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim();
    }
}
