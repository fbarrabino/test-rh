namespace TestRH.Application.Persistencia;

/// <summary>
/// Unit of Work (RNF-06): ejecuta una operación de negocio como una sola transacción.
/// Si la operación termina bien, confirma todos los cambios pendientes; si lanza, deshace todo,
/// descarta los cambios pendientes y vuelve a lanzar la excepción original.
/// </summary>
public interface IUnidadDeTrabajo
{
    Task EjecutarAsync(Func<CancellationToken, Task> operacion, CancellationToken ct = default);
}
