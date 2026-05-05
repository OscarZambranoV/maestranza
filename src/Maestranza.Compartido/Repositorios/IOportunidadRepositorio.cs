using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface IOportunidadRepositorio
{
    Task<IReadOnlyList<OportunidadOrigenDto>> ListarOrigenesPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OportunidadListItemDto>> ListarRecientesPorTenantAsync(long tenantId, int maxFilas, CancellationToken cancellationToken = default);

    Task<bool> ExisteClienteEnTenantAsync(long clienteId, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteOrigenEnTenantAsync(long origenOportunidadId, long tenantId, CancellationToken cancellationToken = default);

    Task<OportunidadEconomicoSnapshot?> ObtenerEconomicoSnapshotAsync(long id, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(OportunidadInsertar filas, CancellationToken cancellationToken = default);

    Task ActualizarCodigoAsync(long id, long tenantId, string codigo, long usuarioModificacion, CancellationToken cancellationToken = default);

    Task<bool> ActualizarAsync(OportunidadActualizar filas, CancellationToken cancellationToken = default);
}
