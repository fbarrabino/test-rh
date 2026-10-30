namespace TestRH.Application.Auditoria;

/// <summary>
/// Contrato C-5 (proveedor: GES-06). Registra una acción en la bitácora de solo inserción (RF-13).
/// El detalle nunca lleva datos personales; el usuario lo resuelve la implementación con C-1.
/// </summary>
public interface IAuditoriaRegistro
{
    Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default);
}
