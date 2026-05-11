using Maestranza.Compartido.Proyecto;

namespace Maestranza.Compartido.Repositorios;

public interface IProyectoFlujoRepositorio
{
    Task<IReadOnlyList<ProyectoFlujoListItemDto>> ListarAsync(long tenantId, int maxFilas, CancellationToken cancellationToken = default);

    Task<ProyectoDashboardMetricasDto> ObtenerMetricasDashboardAsync(long tenantId, long usuarioId, bool esAdminEmpresa, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OportunidadPendienteAprobacionDto>> ListarPendientesAprobacionAsync(long tenantId, long usuarioId, bool esAdminEmpresa, int maxFilas, CancellationToken cancellationToken = default);

    Task<ProyectoFlujoListItemDto?> ObtenerFlujoAsync(long tenantId, string flujoId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProyectoFaseResumenDto>> ObtenerFasesAsync(long tenantId, string flujoId, CancellationToken cancellationToken = default);

    Task<object?> ObtenerDetalleFaseAsync(long tenantId, string flujoId, string tipo, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ClienteSelectorProyectoDto>> ListarClientesAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OportunidadOrigenProyectoDto>> ListarOrigenesAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepartamentoSelectorDto>> ListarDepartamentosAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UsuarioSelectorProyectoDto>> ListarUsuariosAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<long> CrearExpedienteComercialAsync(ExpedienteComercialCrearRow row, CancellationToken cancellationToken = default);

    Task<bool> ExisteExpedienteComercialAsync(long tenantId, long expedienteComercialId, CancellationToken cancellationToken = default);

    Task<long?> ObtenerEstadoOportunidadIdPorCodigoAsync(long tenantId, string codigo, CancellationToken cancellationToken = default);

    Task<long> InsertarOportunidadAsync(ProyectoIniciarOportunidadParametros p, long estadoOportunidadId, CancellationToken cancellationToken = default);

    Task ActualizarCodigoOportunidadAsync(long tenantId, long oportunidadId, string codigo, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<bool> ExisteClienteAsync(long tenantId, long clienteId, CancellationToken cancellationToken = default);

    Task<bool> ExisteOrigenAsync(long tenantId, long origenId, CancellationToken cancellationToken = default);

    Task<bool> ExisteOportunidadAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default);

    Task<bool> SoportaClienteEnCotizacionAsync(CancellationToken cancellationToken = default);

    Task<bool> ExisteFlujoAprobacionActivoAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProyectoEtapaAprobacionRow>> ListarEtapasAprobacionAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<long?> ObtenerDepartamentoOportunidadAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default);

    Task<long> CrearFlujoAprobacionAsync(long tenantId, long oportunidadId, long usuarioAccion, CancellationToken cancellationToken = default);

    Task InsertarPasosAprobacionAsync(long tenantId, long flujoId, IReadOnlyList<ProyectoEtapaAprobacionRow> etapas, long usuarioAccion, CancellationToken cancellationToken = default);

    Task ActualizarEstadoOportunidadAsync(long tenantId, long oportunidadId, long estadoId, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<ProyectoPasoAprobacionRow?> ObtenerPasoPendienteActualAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default);

    Task<bool> UsuarioPuedeAprobarPasoAsync(long tenantId, long pasoId, long usuarioId, bool esAdministrador, CancellationToken cancellationToken = default);

    Task AprobarPasoAsync(long tenantId, long pasoId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default);

    Task RechazarPasoAsync(long tenantId, long pasoId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default);

    Task<bool> TienePasosPendientesAsync(long tenantId, long flujoId, CancellationToken cancellationToken = default);

    Task CerrarFlujoAprobacionAsync(long tenantId, long flujoId, string estadoFlujo, string? comentario, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<long?> ObtenerCotizacionPorOportunidadAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default);

    Task<long> CrearCotizacionDesdeOportunidadAsync(long tenantId, long oportunidadId, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<long> CrearCotizacionDirectaAsync(ProyectoIniciarCotizacionDirectaParametros p, decimal subtotal, decimal montoIva, CancellationToken cancellationToken = default);

    Task ActualizarCodigoCotizacionAsync(long tenantId, long cotizacionId, string codigo, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class ProyectoEtapaAprobacionRow
{
    public int Orden { get; init; }
    public long DepartamentoId { get; init; }
    public long? RolRequeridoId { get; init; }
    public bool bEsObligatoria { get; init; }
}

public sealed class ExpedienteComercialCrearRow
{
    public long TenantId { get; init; }
    public long ClienteId { get; init; }
    public long? ResponsableId { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long UsuarioAccion { get; init; }
}

public sealed class ProyectoPasoAprobacionRow
{
    public long PasoId { get; init; }
    public long FlujoId { get; init; }
    public int Orden { get; init; }
}
