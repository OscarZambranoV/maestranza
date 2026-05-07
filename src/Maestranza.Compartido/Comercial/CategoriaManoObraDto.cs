namespace Maestranza.Compartido.Comercial;

public sealed class CategoriaManoObraListaItemDto
{
    public long IdCategoriaManoObra { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public string ModoPago { get; init; } = string.Empty;
    public decimal TarifaBase { get; init; }
    public string Moneda { get; init; } = "CLP";
    public int CantidadLineasCotizacion { get; init; }
    public int CantidadLineasChangeOrder { get; init; }
    public int CantidadUsuarios { get; init; }
    public int CantidadRecargos { get; init; }
}

public sealed class CategoriaManoObraDetalleDto
{
    public long IdCategoriaManoObra { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public string ModoPago { get; init; } = string.Empty;
    public decimal TarifaBase { get; init; }
    public string Moneda { get; init; } = "CLP";
}

public sealed class CategoriaManoObraInsertRow
{
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public string ModoPago { get; init; } = string.Empty;
    public decimal TarifaBase { get; init; }
    public string Moneda { get; init; } = "CLP";
    public long UsuarioCreacion { get; init; }
}

public sealed class CategoriaManoObraUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public string ModoPago { get; init; } = string.Empty;
    public decimal TarifaBase { get; init; }
    public string Moneda { get; init; } = "CLP";
    public long UsuarioModificacion { get; init; }
}
