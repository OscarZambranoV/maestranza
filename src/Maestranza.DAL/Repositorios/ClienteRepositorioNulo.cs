using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class ClienteRepositorioNulo : IClienteRepositorio
{
    private static readonly IReadOnlyList<ClienteListaItemDto> VacioLista = Array.Empty<ClienteListaItemDto>();

    public Task<IReadOnlyList<ClienteListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(VacioLista);

    public Task<ClienteDetalleDto?> ObtenerPorTenantAsync(long idCliente, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<ClienteDetalleDto?>(null);

    public Task<bool> ExisteRutOtroAsync(
        long tenantId,
        string rutSinDv,
        string digitoVerificador,
        long? excluirId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteRazonSocialOtroAsync(
        long tenantId,
        string razonSocialNormalizada,
        long? excluirId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> TieneReferenciasActivasAsync(long clienteId, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(ClienteInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(ClienteUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long clienteId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<IReadOnlyList<DireccionClienteItemDto>> ListarDireccionesPorClienteAsync(long clienteId, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DireccionClienteItemDto>>(Array.Empty<DireccionClienteItemDto>());

    public Task<long> InsertarDireccionAsync(DireccionClienteInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarDireccionAsync(DireccionClienteUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> DesmarcarPrincipalOtrasDireccionesAsync(long clienteId, long tenantId, long? exceptoIdDireccion, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> ReasignarPrincipalPrimeraDireccionPorClienteAsync(
        long clienteId,
        long tenantId,
        long usuarioModificacion,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadaDireccionAsync(long idDireccion, long clienteId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadasTodasDireccionesClienteAsync(long clienteId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
