using Maestranza.BL.Modelos.PagosCliente;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.PagosCliente;

namespace Maestranza.BL.Servicios;

public interface IPagoClienteServicio
{
    Task<IReadOnlyList<PagoClienteFacturaListDto>> ListarCobranzaAsync(
        long tenantId,
        CancellationToken cancellationToken = default);

    Task<ResultadoServicio<int>> MarcarPagadaAsync(
        long tenantId,
        PagoClienteMarcarPagadaSolicitud solicitud,
        CancellationToken cancellationToken = default);

    Task<ResultadoServicio<int>> MarcarPorPagarAsync(
        long tenantId,
        PagoClienteMarcarPorPagarSolicitud solicitud,
        CancellationToken cancellationToken = default);
}
