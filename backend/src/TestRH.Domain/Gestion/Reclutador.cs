namespace TestRH.Domain.Gestion;

/// <summary>
/// Persona de una empresa que gestiona postulaciones y evaluaciones (esquema <c>gestion</c>, RF-02, RNF-01).
/// <see cref="EmpresaId"/> determina el aislamiento de datos entre organizaciones.
/// </summary>
public sealed class Reclutador
{
    private Reclutador() { }

    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public Guid EmpresaId { get; private set; }
    public string Nombre { get; private set; } = "";
    public string Apellido { get; private set; } = "";
    public bool Activo { get; private set; }

    public static Reclutador Crear(
        Guid usuarioId,
        Guid empresaId,
        string nombre,
        string apellido,
        Guid? id = null)
    {
        if (usuarioId == Guid.Empty)
            throw new ArgumentException("El usuario asociado es obligatorio.", nameof(usuarioId));
        if (empresaId == Guid.Empty)
            throw new ArgumentException("La empresa asociada es obligatoria.", nameof(empresaId));
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre es obligatorio.", nameof(nombre));
        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido es obligatorio.", nameof(apellido));

        return new Reclutador
        {
            Id = id ?? Guid.NewGuid(),
            UsuarioId = usuarioId,
            EmpresaId = empresaId,
            Nombre = nombre.Trim(),
            Apellido = apellido.Trim(),
            Activo = true,
        };
    }

    public void Actualizar(string nombre, string apellido)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre es obligatorio.", nameof(nombre));
        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("El apellido es obligatorio.", nameof(apellido));

        Nombre = nombre.Trim();
        Apellido = apellido.Trim();
    }

    public void CambiarEstado(bool activo) => Activo = activo;
}
