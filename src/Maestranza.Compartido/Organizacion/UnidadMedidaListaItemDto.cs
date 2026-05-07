namespace Maestranza.Compartido.Organizacion;

public sealed class UnidadMedidaListaItemDto
{
    public long IdUnidadMedida { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public int Decimales { get; init; }
}
