namespace Maestranza.Compartido.Proyecto;

public sealed class ProyectoFlujoListItemDto
{
    public string FlujoId { get; init; } = string.Empty;
    public string TipoRaiz { get; init; } = string.Empty;
    public long? ExpedienteComercialId { get; init; }
    public string CodigoExpediente { get; init; } = string.Empty;
    public string EstadoExpediente { get; init; } = string.Empty;
    public long? OportunidadId { get; init; }
    public long? FlujoAprobacionId { get; init; }
    public long? CotizacionId { get; init; }
    public long? ProyectoId { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Titulo { get; init; } = string.Empty;
    public string Cliente { get; init; } = string.Empty;
    public string Origen { get; init; } = string.Empty;
    public string FaseActual { get; init; } = string.Empty;
    public DateTime FechaInicio { get; init; }
    public decimal Monto { get; init; }
    public string EstadoOportunidad { get; init; } = string.Empty;
    public string? EstadoFlujoAprobacion { get; init; }
    public string? EstadoCotizacion { get; init; }
    public string? EstadoProyecto { get; init; }
}

public sealed class ProyectoFaseResumenDto
{
    public string Tipo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string EstadoVisual { get; init; } = string.Empty;
    public string Resumen { get; init; } = string.Empty;
    public bool PuedeAbrir { get; init; }
}

public sealed class ProyectoDetalleFaseDto
{
    public string Tipo { get; init; } = string.Empty;
    public object? Data { get; init; }
}

public sealed class ProyectoCatalogosDto
{
    public IReadOnlyList<ClienteSelectorProyectoDto> Clientes { get; init; } = Array.Empty<ClienteSelectorProyectoDto>();
    public IReadOnlyList<OportunidadOrigenProyectoDto> Origenes { get; init; } = Array.Empty<OportunidadOrigenProyectoDto>();
    public IReadOnlyList<DepartamentoSelectorDto> Departamentos { get; init; } = Array.Empty<DepartamentoSelectorDto>();
    public IReadOnlyList<UsuarioSelectorProyectoDto> Usuarios { get; init; } = Array.Empty<UsuarioSelectorProyectoDto>();
}

public sealed class UsuarioSelectorProyectoDto
{
    public long Id { get; init; }
    public string NombreCompleto { get; init; } = string.Empty;
}

public sealed class ProyectoDashboardDto
{
    public ProyectoDashboardMetricasDto Metricas { get; init; } = new();
    public IReadOnlyList<OportunidadPendienteAprobacionDto> PendientesAprobacion { get; init; } = Array.Empty<OportunidadPendienteAprobacionDto>();
    public IReadOnlyList<ProyectoFlujoListItemDto> Recientes { get; init; } = Array.Empty<ProyectoFlujoListItemDto>();
}

public sealed class ProyectoDashboardMetricasDto
{
    public int TotalOportunidades { get; init; }
    public int EnAprobacion { get; init; }
    public int PendientesAprobacion { get; init; }
    public int Aprobadas { get; init; }
    public int Borradores { get; init; }
}

public sealed class OportunidadPendienteAprobacionDto
{
    public long? ExpedienteComercialId { get; init; }
    public string CodigoExpediente { get; init; } = string.Empty;
    public long OportunidadId { get; init; }
    public string FlujoId { get; init; } = string.Empty;
    public long FlujoAprobacionId { get; init; }
    public long PasoId { get; init; }
    public int Orden { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Titulo { get; init; } = string.Empty;
    public string Cliente { get; init; } = string.Empty;
    public string Responsable { get; init; } = string.Empty;
    public string DepartamentoAprobador { get; init; } = string.Empty;
    public string? RolRequerido { get; init; }
    public string EstadoOportunidad { get; init; } = string.Empty;
    public DateTime FechaCreacion { get; init; }
    public DateTime FechaInicioFlujo { get; init; }
    public DateTime? PlazoRespuesta { get; init; }
    public decimal MontoEstimado { get; init; }
}

public sealed class ClienteSelectorProyectoDto
{
    public long Id { get; init; }
    public string Nombre { get; init; } = string.Empty;
}

public sealed class OportunidadOrigenProyectoDto
{
    public long Id { get; init; }
    public string Nombre { get; init; } = string.Empty;
}

public sealed class ProyectoIniciarOportunidadParametros
{
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public long? ExpedienteComercialId { get; init; }
    public long ClienteId { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long OrigenOportunidadId { get; init; }
    public long? DepartamentoId { get; init; }
    public string? OrigenDetalle { get; init; }
    public string? CodigoReferencia { get; init; }
    public string? ContactoNombre { get; init; }
    public string? TelefonoContacto { get; init; }
    public decimal? MontoEstimadoCliente { get; init; }
    public decimal? CostoEstimadoInterno { get; init; }
    public DateOnly? PlazoRespuesta { get; init; }
    public int? PlazoEjecucionDiasHabiles { get; init; }
    public DateOnly? FechaEstimadaInicio { get; init; }
    public DateOnly? FechaEstimadaEntrega { get; init; }
}

public sealed class ProyectoIniciarCotizacionDirectaParametros
{
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public long? ExpedienteComercialId { get; init; }
    public long ClienteId { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public int ValidezDias { get; init; } = 15;
    public DateOnly? FechaEstimadaInicio { get; init; }
    public DateOnly? FechaEstimadaEntrega { get; init; }
    public string? FormaPago { get; init; }
    public decimal TotalEstimado { get; init; }
}

public sealed class ProyectoAccionOportunidadParametros
{
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public bool EsAdministrador { get; init; }
    public long OportunidadId { get; init; }
    public string? Comentario { get; init; }
}
