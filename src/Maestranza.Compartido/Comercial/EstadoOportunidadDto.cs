namespace Maestranza.Compartido.Comercial;

public sealed class EstadoOportunidadListaItemDto
{
    public long IdEstado { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public int Orden { get; init; }
    public bool bEsEstadoSistema { get; init; }
    public bool bEsEstadoFinal { get; init; }
    public string? Color { get; init; }
}
