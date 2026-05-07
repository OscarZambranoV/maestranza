using Maestranza.Compartido.PagosCliente;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class PagoClienteRepositorioNulo : IPagoClienteRepositorio
{
    private static readonly IReadOnlyList<PagoClienteFacturaListDto> Vacio =
        Array.Empty<PagoClienteFacturaListDto>();

    public Task<IReadOnlyList<PagoClienteFacturaListDto>> ListarCobranzaAsync(
        long tenantId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);

    public Task<PagoClienteFacturaSnapshotDto?> ObtenerFacturaParaPagoAsync(
        long tenantId,
        long idFacturaCliente,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<PagoClienteFacturaSnapshotDto?>(null);

    public Task<int> MarcarPagadaAsync(
        long tenantId,
        long idFacturaCliente,
        DateOnly fechaPago,
        string metodoPago,
        string? referenciaPago,
        string? notasPago,
        decimal montoPagado,
        long usuarioAccion,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarPorPagarAsync(
        long tenantId,
        long idFacturaCliente,
        long usuarioAccion,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> RecalcularResumenProyectoAsync(
        long tenantId,
        long proyectoId,
        string? notasPago,
        long usuarioAccion,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
