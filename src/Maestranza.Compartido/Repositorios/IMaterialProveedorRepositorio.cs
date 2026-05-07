using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface IMaterialProveedorRepositorio
{
    Task<IReadOnlyList<MaterialProveedorItemDto>> ListarPorMaterialAsync(long materialId, long tenantId, CancellationToken cancellationToken = default);

    Task<MaterialProveedorItemDto?> ObtenerAsync(long id, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteCombinacionMaterialProveedorAsync(long tenantId, long materialId, long proveedorId, long? excluirId, CancellationToken cancellationToken = default);

    Task<int> DesmarcarPreferidosAsync(long materialId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(MaterialProveedorInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(MaterialProveedorUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long id, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}
