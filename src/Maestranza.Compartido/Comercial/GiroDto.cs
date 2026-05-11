namespace Maestranza.Compartido.Comercial;

public sealed class GiroListaItemDto
{
    public long IdGiro { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public int Orden { get; init; }
    public bool EsFavorito { get; init; }
    public int OrdenFavorito { get; init; }
}
