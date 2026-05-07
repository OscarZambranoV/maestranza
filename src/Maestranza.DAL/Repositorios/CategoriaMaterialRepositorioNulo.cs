using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class CategoriaMaterialRepositorioNulo : ICategoriaMaterialRepositorio
{
    private static readonly IReadOnlyList<CategoriaMaterialListaItemDto> VacioLista = Array.Empty<CategoriaMaterialListaItemDto>();

    public Task<IReadOnlyList<CategoriaMaterialListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(VacioLista);

    public Task<CategoriaMaterialDetalleDto?> ObtenerPorTenantAsync(long idCategoria, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<CategoriaMaterialDetalleDto?>(null);

    public Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? categoriaPadreId, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> TieneMaterialesAsociadosAsync(long categoriaId, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> TieneSubcategoriasAsync(long categoriaId, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(CategoriaMaterialInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(CategoriaMaterialUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long categoriaId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
