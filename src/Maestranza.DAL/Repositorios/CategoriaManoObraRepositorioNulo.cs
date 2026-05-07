using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class CategoriaManoObraRepositorioNulo : ICategoriaManoObraRepositorio
{
    private static readonly IReadOnlyList<CategoriaManoObraListaItemDto> VacioLista = Array.Empty<CategoriaManoObraListaItemDto>();

    public Task<IReadOnlyList<CategoriaManoObraListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(VacioLista);

    public Task<CategoriaManoObraDetalleDto?> ObtenerPorTenantAsync(long idCategoriaManoObra, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<CategoriaManoObraDetalleDto?>(null);

    public Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigoNormalizado, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> TieneUsoAsync(long idCategoriaManoObra, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(CategoriaManoObraInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(CategoriaManoObraUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long idCategoriaManoObra, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
