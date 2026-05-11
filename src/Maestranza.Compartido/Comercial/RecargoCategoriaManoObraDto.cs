namespace Maestranza.Compartido.Comercial;

public sealed class RecargoCategoriaManoObraListaItemDto
{
    public long IdRecargo { get; init; }
    public long CategoriaManoObraId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public decimal Porcentaje { get; init; }
    public string? Descripcion { get; init; }
    public bool EsAutomatico { get; init; }
}

public sealed class RecargoCategoriaManoObraInsertRow
{
    public long TenantId { get; init; }
    public long CategoriaManoObraId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public decimal Porcentaje { get; init; }
    public string? Descripcion { get; init; }
    public bool EsAutomatico { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class RecargoCategoriaManoObraUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public decimal Porcentaje { get; init; }
    public string? Descripcion { get; init; }
    public bool EsAutomatico { get; init; }
    public long UsuarioModificacion { get; init; }
}