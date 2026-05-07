namespace Maestranza.Compartido.Comercial;

public sealed class MaterialProveedorItemDto
{
    public long Id { get; init; }
    public long ProveedorId { get; init; }
    public string ProveedorRazonSocial { get; init; } = string.Empty;
    public decimal PrecioActual { get; init; }
    public string Moneda { get; init; } = "CLP";
    public string? CodigoProveedor { get; init; }
    public int? LeadTimeDias { get; init; }
    public bool EsPreferido { get; init; }
    public string? Notas { get; init; }
}

public sealed class MaterialProveedorInsertRow
{
    public long TenantId { get; init; }
    public long MaterialId { get; init; }
    public long ProveedorId { get; init; }
    public decimal PrecioActual { get; init; }
    public string Moneda { get; init; } = "CLP";
    public string? CodigoProveedor { get; init; }
    public int? LeadTimeDias { get; init; }
    public int EsPreferido { get; init; }
    public string? Notas { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class MaterialProveedorUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public long MaterialId { get; init; }
    public decimal PrecioActual { get; init; }
    public string Moneda { get; init; } = "CLP";
    public string? CodigoProveedor { get; init; }
    public int? LeadTimeDias { get; init; }
    public int EsPreferido { get; init; }
    public string? Notas { get; init; }
    public long UsuarioModificacion { get; init; }
}
