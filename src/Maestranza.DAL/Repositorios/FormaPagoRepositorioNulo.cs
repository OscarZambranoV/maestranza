using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class FormaPagoRepositorioNulo : IFormaPagoRepositorio
{
    private static readonly IReadOnlyList<FormaPagoListaItemDto> Vacio = Array.Empty<FormaPagoListaItemDto>();

    public Task<IReadOnlyList<FormaPagoListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);

    public Task<FormaPagoListaItemDto?> ObtenerPorTenantAsync(long idFormaPago, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<FormaPagoListaItemDto?>(null);

    public Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> EstaUsadaEnCotizacionAsync(long idFormaPago, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(FormaPagoInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(FormaPagoUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long idFormaPago, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}