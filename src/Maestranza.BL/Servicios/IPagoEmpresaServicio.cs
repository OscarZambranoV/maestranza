using Maestranza.BL.Modelos.PagosEmpresa;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.PagosEmpresa;

namespace Maestranza.BL.Servicios;

public interface IPagoEmpresaServicio
{
    Task<IReadOnlyList<PagoEmpresaFacturaListDto>> ListarFacturasAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PagoEmpresaFacturaListDto>> ListarHistorialAsync(int idEmpresa, int anio, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<int>> GuardarConfiguracionAsync(PagoEmpresaConfiguracionSolicitud solicitud, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<int>> MarcarPagadaAsync(PagoEmpresaMarcarPagadaSolicitud solicitud, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<int>> MarcarPorPagarAsync(PagoEmpresaMarcarPorPagarSolicitud solicitud, CancellationToken cancellationToken = default);
}
