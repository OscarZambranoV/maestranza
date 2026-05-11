using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class GiroRepositorioNulo : IGiroRepositorio
{
    private static readonly IReadOnlyList<GiroListaItemDto> Vacio = Array.Empty<GiroListaItemDto>();

    public Task<IReadOnlyList<GiroListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);

    public Task<GiroListaItemDto?> ObtenerPorTenantAsync(long idGiro, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<GiroListaItemDto?>(null);

    public Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteActivoAsync(long idGiro, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> EstaUsadoPorProveedorAsync(long idGiro, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(GiroInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(GiroUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> ActualizarFavoritoAsync(GiroFavoritoUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long idGiro, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
