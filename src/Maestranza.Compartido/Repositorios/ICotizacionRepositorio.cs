using Maestranza.Compartido.Proyecto;

namespace Maestranza.Compartido.Repositorios;

public interface ICotizacionRepositorio
{
    Task<IReadOnlyList<CotizacionListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);
    Task<CotizacionDetalleDto?> ObtenerAsync(long tenantId, long cotizacionId, CancellationToken cancellationToken = default);
    Task<CotizacionCatalogosDto> ObtenerCatalogosAsync(long tenantId, CancellationToken cancellationToken = default);
    Task<int> ActualizarCabeceraAsync(CotizacionSaveRow row, CancellationToken cancellationToken = default);
    Task<long> GuardarLineaAsync(LineaCotizacionSaveRow row, CancellationToken cancellationToken = default);
    Task<int> EliminarLineaAsync(long tenantId, long lineaId, long usuarioAccion, CancellationToken cancellationToken = default);
    Task RecalcularTotalesAsync(long tenantId, long cotizacionId, long usuarioAccion, CancellationToken cancellationToken = default);
    Task<int> CambiarEstadoAsync(long tenantId, long cotizacionId, string estado, long usuarioAccion, CancellationToken cancellationToken = default);
    Task<int> EnviarAEvaluacionAsync(long tenantId, long cotizacionId, long usuarioAccion, CancellationToken cancellationToken = default);
    Task<int> AprobarInternaAsync(long tenantId, long cotizacionId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default);
    Task<int> RechazarInternaAsync(long tenantId, long cotizacionId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default);
    Task<bool> TieneAprobacionInternaAsync(long tenantId, long cotizacionId, CancellationToken cancellationToken = default);
    Task CerrarOportunidadComoGanadaAsync(long tenantId, long oportunidadId, long usuarioAccion, CancellationToken cancellationToken = default);
    Task<long?> ObtenerProyectoPorCotizacionAsync(long tenantId, long cotizacionId, CancellationToken cancellationToken = default);
    Task<long> CrearProyectoDesdeCotizacionAsync(long tenantId, long cotizacionId, long jefeProyectoId, long usuarioAccion, CancellationToken cancellationToken = default);
    Task<int> SembrarPlanificacionInicialAsync(long tenantId, long proyectoId, long usuarioAccion, CancellationToken cancellationToken = default);
}
