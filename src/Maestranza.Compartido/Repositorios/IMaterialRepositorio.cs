using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface IMaterialRepositorio
{
    Task<IReadOnlyList<MaterialListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<MaterialDetalleDto?> ObtenerPorTenantAsync(long idMaterial, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteSkuOtroAsync(long tenantId, string skuNormalizado, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> TieneMovimientoStockActivoAsync(long materialId, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> TieneMaterialProveedorActivoAsync(long materialId, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(MaterialInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(MaterialUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long materialId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}
