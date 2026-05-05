using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class OportunidadRepositorioNulo : IOportunidadRepositorio
{
    private static readonly IReadOnlyList<OportunidadOrigenDto> OrigenesVacio = Array.Empty<OportunidadOrigenDto>();
    private static readonly IReadOnlyList<OportunidadListItemDto> ListaVacia = Array.Empty<OportunidadListItemDto>();

    public Task<IReadOnlyList<OportunidadOrigenDto>> ListarOrigenesPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(OrigenesVacio);

    public Task<IReadOnlyList<OportunidadListItemDto>> ListarRecientesPorTenantAsync(long tenantId, int maxFilas, CancellationToken cancellationToken = default) =>
        Task.FromResult(ListaVacia);

    public Task<bool> ExisteClienteEnTenantAsync(long clienteId, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteOrigenEnTenantAsync(long origenOportunidadId, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<OportunidadEconomicoSnapshot?> ObtenerEconomicoSnapshotAsync(
        long id,
        long tenantId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<OportunidadEconomicoSnapshot?>(null);

    public Task<long> InsertarAsync(OportunidadInsertar filas, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task ActualizarCodigoAsync(long id, long tenantId, string codigo, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<bool> ActualizarAsync(OportunidadActualizar filas, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}
