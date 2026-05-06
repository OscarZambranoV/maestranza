namespace Maestranza.Compartido.Comercial;

public sealed class OrigenOportunidadListaItemDto
{
    public long IdOrigen { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
}
