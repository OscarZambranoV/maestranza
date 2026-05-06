namespace Maestranza.Compartido.Comercial;

public sealed class ClienteDetalleDto
{
    public long IdCliente { get; init; }
    public string Rut { get; init; } = string.Empty;
    public string RazonSocial { get; init; } = string.Empty;
    public string? NombreFantasia { get; init; }
    public string? Giro { get; init; }
    public string TipoCliente { get; init; } = string.Empty;
    public string? SegmentoComercial { get; init; }
    public string? Telefono { get; init; }
    public string? Email { get; init; }
    public string? SitioWeb { get; init; }
    public string? Contacto { get; init; }
    public string? Notas { get; init; }
    public IReadOnlyList<DireccionClienteItemDto> Direcciones { get; init; } = Array.Empty<DireccionClienteItemDto>();
}
