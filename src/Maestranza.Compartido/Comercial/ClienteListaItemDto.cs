namespace Maestranza.Compartido.Comercial;

public sealed class ClienteListaItemDto
{
    public long IdCliente { get; init; }
    public string Rut { get; init; } = string.Empty;
    public string RazonSocial { get; init; } = string.Empty;
    public string? NombreFantasia { get; init; }
    public string? Telefono { get; init; }
    public string? Email { get; init; }
    public string TipoCliente { get; init; } = string.Empty;
}
