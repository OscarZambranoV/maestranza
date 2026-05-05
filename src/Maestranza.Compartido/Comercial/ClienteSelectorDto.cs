namespace Maestranza.Compartido.Comercial;

public sealed class ClienteSelectorDto
{
    public long Id { get; init; }
    public string RazonSocial { get; init; } = string.Empty;
    public string? NombreFantasia { get; init; }

    public string NombreMostrar =>
        !string.IsNullOrWhiteSpace(NombreFantasia) ? NombreFantasia!.Trim() : RazonSocial;
}
