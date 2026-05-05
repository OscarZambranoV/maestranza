using Maestranza.Compartido.PagosEmpresa;

namespace Maestranza.Compartido.Repositorios;

public interface IPagoEmpresaRepositorio
{
    Task<IReadOnlyList<PagoEmpresaFacturaListDto>> ListarResumenTenantsActivosAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PagoEmpresaFacturaListDto>> ListarHistorialAnioAsync(int idTenant, int anio, CancellationToken cancellationToken = default);

    Task<int> GuardarCalendarioTenantAsync(
        int idTenant,
        string tipoPagoDefault,
        int diaPagoDefault,
        int mesPagoDefault,
        bool cobroPrimerMesInmediato,
        long usuarioModificacion,
        CancellationToken cancellationToken = default);

    Task<(long SuscripcionTenantId, long TenantId, decimal MontoMensual)?> ObtenerSuscripcionActivaEconomicaAsync(
        int idTenant,
        CancellationToken cancellationToken = default);

    Task<int> UpsertMarcarPagadaAsync(
        long tenantId,
        long suscripcionTenantId,
        DateOnly periodo,
        DateOnly fechaPago,
        string metodoPago,
        string? numeroComprobante,
        string? observacion,
        decimal montoFacturado,
        long usuarioAccion,
        CancellationToken cancellationToken = default);

    Task<int> MarcarPorPagarAsync(
        int idTenant,
        DateOnly periodo,
        long usuarioAccion,
        CancellationToken cancellationToken = default);
}
