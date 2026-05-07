namespace Maestranza.Compartido.Comercial;

public sealed class MaterialListaItemDto
{
    public long IdMaterial { get; init; }
    public string Sku { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? CategoriaNombre { get; init; }
    public string? UnidadMedidaCodigo { get; init; }
    public decimal PrecioReferencia { get; init; }
    public string MonedaReferencia { get; init; } = "CLP";
    public bool EsConsumible { get; init; }
    public bool EsInventariable { get; init; }
}

public record MaterialDetalleDto
{
    public long IdMaterial { get; init; }
    public string Sku { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long? CategoriaId { get; init; }
    public string? CategoriaNombre { get; init; }
    public long UnidadMedidaId { get; init; }
    public string? UnidadMedidaCodigo { get; init; }
    public string? UnidadMedidaNombre { get; init; }
    public string? FotoUrl { get; init; }
    public string? Norma { get; init; }
    public string? MaterialTipo { get; init; }
    public decimal? Espesor { get; init; }
    public decimal? Largo { get; init; }
    public decimal? Ancho { get; init; }
    public decimal? Alto { get; init; }
    public decimal? Diametro { get; init; }
    public decimal PrecioReferencia { get; init; }
    public string MonedaReferencia { get; init; } = "CLP";
    public decimal MermaPorcentaje { get; init; }
    public bool EsConsumible { get; init; }
    public bool EsInventariable { get; init; }
    public IReadOnlyList<MaterialProveedorItemDto> Proveedores { get; init; } = Array.Empty<MaterialProveedorItemDto>();
}

public sealed class MaterialInsertRow
{
    public long TenantId { get; init; }
    public string Sku { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long? CategoriaId { get; init; }
    public long UnidadMedidaId { get; init; }
    public string? FotoUrl { get; init; }
    public string? Norma { get; init; }
    public string? Material { get; init; }
    public decimal? Espesor { get; init; }
    public decimal? Largo { get; init; }
    public decimal? Ancho { get; init; }
    public decimal? Alto { get; init; }
    public decimal? Diametro { get; init; }
    public decimal PrecioReferencia { get; init; }
    public string MonedaReferencia { get; init; } = "CLP";
    public decimal MermaPorcentaje { get; init; }
    public int EsConsumible { get; init; }
    public int EsInventariable { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class MaterialUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string Sku { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long? CategoriaId { get; init; }
    public long UnidadMedidaId { get; init; }
    public string? FotoUrl { get; init; }
    public string? Norma { get; init; }
    public string? Material { get; init; }
    public decimal? Espesor { get; init; }
    public decimal? Largo { get; init; }
    public decimal? Ancho { get; init; }
    public decimal? Alto { get; init; }
    public decimal? Diametro { get; init; }
    public decimal PrecioReferencia { get; init; }
    public string MonedaReferencia { get; init; } = "CLP";
    public decimal MermaPorcentaje { get; init; }
    public int EsConsumible { get; init; }
    public int EsInventariable { get; init; }
    public long UsuarioModificacion { get; init; }
}
