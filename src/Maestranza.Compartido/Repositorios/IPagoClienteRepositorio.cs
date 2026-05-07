using Maestranza.Compartido.PagosCliente;

namespace Maestranza.Compartido.Repositorios;

public interface IPagoClienteRepositorio
{
    Task<IReadOnlyList<PagoClienteFacturaListDto>> ListarCobranzaAsync(
        long tenantId,
        CancellationToken cancellationToken = default);

    Task<PagoClienteFacturaSnapshotDto?> ObtenerFacturaParaPagoAsync(
        long tenantId,
        long idFacturaCliente,
        CancellationToken cancellationToken = default);

    Task<int> MarcarPagadaAsync(
        long tenantId,
        long idFacturaCliente,
        DateOnly fechaPago,
        string metodoPago,
        string? referenciaPago,
        string? notasPago,
        decimal montoPagado,
        long usuarioAccion,
        CancellationToken cancellationToken = default);

    Task<int> MarcarPorPagarAsync(
        long tenantId,
        long idFacturaCliente,
        long usuarioAccion,
        CancellationToken cancellationToken = default);

    Task<int> RecalcularResumenProyectoAsync(
        long tenantId,
        long proyectoId,
        string? notasPago,
        long usuarioAccion,
        CancellationToken cancellationToken = default);
}
