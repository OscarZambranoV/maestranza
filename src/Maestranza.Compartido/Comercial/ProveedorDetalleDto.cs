namespace Maestranza.Compartido.Comercial;

public sealed class ProveedorDetalleDto
{
    public long IdProveedor { get; init; }
    public string Rut { get; init; } = string.Empty;
    public string RazonSocial { get; init; } = string.Empty;
    public string? NombreFantasia { get; init; }
    public string? Giro { get; init; }
    public string TipoProveedor { get; init; } = string.Empty;
    public string? Telefono { get; init; }
    public string? Email { get; init; }
    public string? SitioWeb { get; init; }
    public string? Dominio { get; init; }
    public string? Direccion { get; init; }
    public string? Contacto { get; init; }
    public string? Notas { get; init; }
}
