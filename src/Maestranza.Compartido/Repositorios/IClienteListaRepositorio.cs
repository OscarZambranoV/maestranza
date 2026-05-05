using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface IClienteListaRepositorio
{
    Task<IReadOnlyList<ClienteSelectorDto>> ListarActivosPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);
}
