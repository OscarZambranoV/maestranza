using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface ICategoriaMaterialRepositorio
{
    Task<IReadOnlyList<CategoriaMaterialListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<CategoriaMaterialDetalleDto?> ObtenerPorTenantAsync(long idCategoria, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? categoriaPadreId, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> TieneMaterialesAsociadosAsync(long categoriaId, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> TieneSubcategoriasAsync(long categoriaId, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(CategoriaMaterialInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(CategoriaMaterialUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long categoriaId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}
