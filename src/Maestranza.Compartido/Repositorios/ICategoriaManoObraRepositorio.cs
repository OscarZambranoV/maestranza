using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface ICategoriaManoObraRepositorio
{
    Task<IReadOnlyList<CategoriaManoObraListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<CategoriaManoObraDetalleDto?> ObtenerPorTenantAsync(long idCategoriaManoObra, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigoNormalizado, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> TieneUsoAsync(long idCategoriaManoObra, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(CategoriaManoObraInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(CategoriaManoObraUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long idCategoriaManoObra, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}
