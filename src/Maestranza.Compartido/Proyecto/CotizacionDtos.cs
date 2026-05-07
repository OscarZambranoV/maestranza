namespace Maestranza.Compartido.Proyecto;

public sealed class CotizacionListaItemDto
{
    public long IdCotizacion { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Titulo { get; init; } = string.Empty;
    public string OrigenCotizacion { get; init; } = string.Empty;
    public string? OportunidadCodigo { get; init; }
    public string? Cliente { get; init; }
    public int Version { get; init; }
    public DateTime FechaEmision { get; init; }
    public DateTime? FechaVencimiento { get; init; }
    public string Estado { get; init; } = string.Empty;
    public decimal SubtotalLineas { get; init; }
    public decimal MontoIVA { get; init; }
    public decimal TotalConIVA { get; init; }
    public int CantidadLineas { get; init; }
    public long? ProyectoId { get; init; }
}

public sealed class CotizacionDetalleDto
{
    public long IdCotizacion { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string OrigenCotizacion { get; init; } = string.Empty;
    public long? OportunidadId { get; init; }
    public long ClienteId { get; init; }
    public string? OportunidadCodigo { get; init; }
    public string? Cliente { get; init; }
    public int Version { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public DateTime FechaEmision { get; init; }
    public int ValidezDias { get; init; }
    public DateTime? FechaVencimiento { get; init; }
    public int? PlazoEjecucionDiasHabiles { get; init; }
    public DateTime? FechaEstimadaInicio { get; init; }
    public DateTime? FechaEstimadaEntrega { get; init; }
    public long? FormaPagoId { get; init; }
    public string? FormaPago { get; init; }
    public string? CondicionesComerciales { get; init; }
    public string? NotasInternas { get; init; }
    public string? NotasCliente { get; init; }
    public decimal SubtotalLineas { get; init; }
    public decimal SubtotalFinal { get; init; }
    public bool EsExentoIVA { get; init; }
    public decimal? TasaIVA { get; init; }
    public decimal MontoIVA { get; init; }
    public decimal TotalConIVA { get; init; }
    public string Estado { get; init; } = string.Empty;
    public long? ProyectoId { get; init; }
    public IReadOnlyList<LineaCotizacionDto> Lineas { get; init; } = Array.Empty<LineaCotizacionDto>();
}

public sealed class LineaCotizacionDto
{
    public long IdLineaCotizacion { get; init; }
    public long CotizacionId { get; init; }
    public int Orden { get; init; }
    public string TipoLinea { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;
    public long? MaterialId { get; init; }
    public string? MaterialNombre { get; init; }
    public long? CategoriaManoObraId { get; init; }
    public string? CategoriaManoObraNombre { get; init; }
    public long? ProveedorId { get; init; }
    public string? ProveedorNombre { get; init; }
    public long UnidadMedidaId { get; init; }
    public string UnidadMedidaCodigo { get; init; } = string.Empty;
    public decimal Cantidad { get; init; }
    public decimal PrecioUnitario { get; init; }
    public decimal MermaPorcentaje { get; init; }
    public decimal DescuentoPorcentaje { get; init; }
    public decimal Subtotal { get; init; }
    public string? FuentePrecio { get; init; }
    public string? Supuestos { get; init; }
    public string? Notas { get; init; }
}

public sealed class CotizacionCatalogosDto
{
    public IReadOnlyList<CotizacionSelectorDto> Materiales { get; init; } = Array.Empty<CotizacionSelectorDto>();
    public IReadOnlyList<CotizacionSelectorDto> CategoriasManoObra { get; init; } = Array.Empty<CotizacionSelectorDto>();
    public IReadOnlyList<CotizacionSelectorDto> Proveedores { get; init; } = Array.Empty<CotizacionSelectorDto>();
    public IReadOnlyList<CotizacionSelectorDto> UnidadesMedida { get; init; } = Array.Empty<CotizacionSelectorDto>();
    public IReadOnlyList<CotizacionSelectorDto> Usuarios { get; init; } = Array.Empty<CotizacionSelectorDto>();
    public IReadOnlyList<CotizacionSelectorDto> FormasPago { get; init; } = Array.Empty<CotizacionSelectorDto>();
}

public sealed class CotizacionSelectorDto
{
    public long Id { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public decimal? Precio { get; init; }
    public long? UnidadMedidaId { get; init; }
}

public sealed class CotizacionSaveRow
{
    public long IdCotizacion { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public DateTime FechaEmision { get; init; }
    public int ValidezDias { get; init; }
    public int? PlazoEjecucionDiasHabiles { get; init; }
    public DateTime? FechaEstimadaInicio { get; init; }
    public DateTime? FechaEstimadaEntrega { get; init; }
    public long? FormaPagoId { get; init; }
    public string? FormaPago { get; init; }
    public string? CondicionesComerciales { get; init; }
    public string? NotasInternas { get; init; }
    public string? NotasCliente { get; init; }
    public bool EsExentoIVA { get; init; }
    public decimal TasaIVA { get; init; }
}

public sealed class LineaCotizacionSaveRow
{
    public long IdLineaCotizacion { get; init; }
    public long TenantId { get; init; }
    public long CotizacionId { get; init; }
    public long UsuarioAccion { get; init; }
    public int Orden { get; init; }
    public string TipoLinea { get; init; } = string.Empty;
    public string Descripcion { get; init; } = string.Empty;
    public long? MaterialId { get; init; }
    public long? CategoriaManoObraId { get; init; }
    public long? ProveedorId { get; init; }
    public long UnidadMedidaId { get; init; }
    public decimal Cantidad { get; init; }
    public decimal PrecioUnitario { get; init; }
    public decimal MermaPorcentaje { get; init; }
    public decimal DescuentoPorcentaje { get; init; }
    public decimal Subtotal { get; init; }
    public string? FuentePrecio { get; init; }
    public string? Supuestos { get; init; }
    public string? Notas { get; init; }
}
