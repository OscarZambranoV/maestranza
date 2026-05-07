namespace Maestranza.Compartido.Comercial;

public sealed class CategoriaMaterialListaItemDto
{
    public long IdCategoria { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public long? CategoriaPadreId { get; init; }
    public string? CategoriaPadreNombre { get; init; }
    public int CantidadMateriales { get; init; }
    public int CantidadSubcategorias { get; init; }
}

public sealed class CategoriaMaterialDetalleDto
{
    public long IdCategoria { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public long? CategoriaPadreId { get; init; }
    public string? CategoriaPadreNombre { get; init; }
}

public sealed class CategoriaMaterialInsertRow
{
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public long? CategoriaPadreId { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class CategoriaMaterialUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public long? CategoriaPadreId { get; init; }
    public long UsuarioModificacion { get; init; }
}
