using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class MaterialRepositorioNulo : IMaterialRepositorio
{
    private static readonly IReadOnlyList<MaterialListaItemDto> VacioLista = Array.Empty<MaterialListaItemDto>();

    public Task<IReadOnlyList<MaterialListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(VacioLista);

    public Task<MaterialDetalleDto?> ObtenerPorTenantAsync(long idMaterial, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<MaterialDetalleDto?>(null);

    public Task<bool> ExisteSkuOtroAsync(long tenantId, string skuNormalizado, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> TieneMovimientoStockActivoAsync(long materialId, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> TieneMaterialProveedorActivoAsync(long materialId, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(MaterialInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(MaterialUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long materialId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
