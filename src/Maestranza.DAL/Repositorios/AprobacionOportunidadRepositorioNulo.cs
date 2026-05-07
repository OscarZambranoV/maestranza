using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class AprobacionOportunidadRepositorioNulo : IAprobacionOportunidadRepositorio
{
    public Task<IReadOnlyList<EtapaAprobacionOportunidadDto>> ListarEtapasAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<EtapaAprobacionOportunidadDto>>(Array.Empty<EtapaAprobacionOportunidadDto>());

    public Task<EtapaAprobacionOportunidadDto?> ObtenerEtapaAsync(long tenantId, long idEtapa, CancellationToken cancellationToken = default) =>
        Task.FromResult<EtapaAprobacionOportunidadDto?>(null);

    public Task<IReadOnlyList<DepartamentoSelectorDto>> ListarDepartamentosAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DepartamentoSelectorDto>>(Array.Empty<DepartamentoSelectorDto>());

    public Task<IReadOnlyList<RolSelectorDto>> ListarRolesAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RolSelectorDto>>(Array.Empty<RolSelectorDto>());

    public Task<bool> ExisteDepartamentoAsync(long tenantId, long departamentoId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteRolAsync(long tenantId, long rolId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteOrdenOtroAsync(long tenantId, int orden, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> EstaUsadaEnFlujoAsync(long tenantId, long idEtapa, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarEtapaAsync(EtapaAprobacionOportunidadGuardarParametros p, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarEtapaAsync(EtapaAprobacionOportunidadGuardarParametros p, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> EliminarEtapaAsync(long tenantId, long idEtapa, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
