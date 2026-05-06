namespace Maestranza.Compartido.Comercial;

public sealed class ProveedorListaItemDto
{
    public long IdProveedor { get; init; }
    public string Rut { get; init; } = string.Empty;
    public string RazonSocial { get; init; } = string.Empty;
    public string? NombreFantasia { get; init; }
    public string? Giro { get; init; }
    public string? Telefono { get; init; }
    public string? Email { get; init; }
    public string TipoProveedor { get; init; } = string.Empty;
}
