using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class RecargoCategoriaManoObraRepositorioNulo : IRecargoCategoriaManoObraRepositorio
{
    private static readonly IReadOnlyList<RecargoCategoriaManoObraListaItemDto> Vacio = Array.Empty<RecargoCategoriaManoObraListaItemDto>();

    public Task<IReadOnlyList<RecargoCategoriaManoObraListaItemDto>> ListarPorCategoriaAsync(long categoriaManoObraId, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);

    public Task<RecargoCategoriaManoObraListaItemDto?> ObtenerPorTenantAsync(long idRecargo, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<RecargoCategoriaManoObraListaItemDto?>(null);

    public Task<bool> ExisteNombreOtroAsync(long categoriaManoObraId, long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(RecargoCategoriaManoObraInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(RecargoCategoriaManoObraUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long idRecargo, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}