using Maestranza.Compartido.Proyecto;

namespace Maestranza.Compartido.Repositorios;

public interface IAprobacionOportunidadRepositorio
{
    Task<IReadOnlyList<EtapaAprobacionOportunidadDto>> ListarEtapasAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<EtapaAprobacionOportunidadDto?> ObtenerEtapaAsync(long tenantId, long idEtapa, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepartamentoSelectorDto>> ListarDepartamentosAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RolSelectorDto>> ListarRolesAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteDepartamentoAsync(long tenantId, long departamentoId, CancellationToken cancellationToken = default);

    Task<bool> ExisteRolAsync(long tenantId, long rolId, CancellationToken cancellationToken = default);

    Task<bool> ExisteOrdenOtroAsync(long tenantId, int orden, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> EstaUsadaEnFlujoAsync(long tenantId, long idEtapa, CancellationToken cancellationToken = default);

    Task<long> InsertarEtapaAsync(EtapaAprobacionOportunidadGuardarParametros p, CancellationToken cancellationToken = default);

    Task<int> ActualizarEtapaAsync(EtapaAprobacionOportunidadGuardarParametros p, CancellationToken cancellationToken = default);

    Task<int> EliminarEtapaAsync(long tenantId, long idEtapa, long usuarioAccion, CancellationToken cancellationToken = default);
}
