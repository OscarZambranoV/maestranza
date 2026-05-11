using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface IRecargoCategoriaManoObraRepositorio
{
    Task<IReadOnlyList<RecargoCategoriaManoObraListaItemDto>> ListarPorCategoriaAsync(long categoriaManoObraId, long tenantId, CancellationToken cancellationToken = default);

    Task<RecargoCategoriaManoObraListaItemDto?> ObtenerPorTenantAsync(long idRecargo, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteNombreOtroAsync(long categoriaManoObraId, long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(RecargoCategoriaManoObraInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(RecargoCategoriaManoObraUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long idRecargo, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}