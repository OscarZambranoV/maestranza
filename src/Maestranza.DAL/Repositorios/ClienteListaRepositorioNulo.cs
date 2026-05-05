using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class ClienteListaRepositorioNulo : IClienteListaRepositorio
{
    private static readonly IReadOnlyList<ClienteSelectorDto> Vacio = Array.Empty<ClienteSelectorDto>();

    public Task<IReadOnlyList<ClienteSelectorDto>> ListarActivosPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);
}
