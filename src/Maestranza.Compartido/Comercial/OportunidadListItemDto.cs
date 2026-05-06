namespace Maestranza.Compartido.Comercial;

public sealed class OportunidadListItemDto
{
    public long Id { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Titulo { get; init; } = string.Empty;
    public long EstadoOportunidadId { get; init; }
    public string Estado { get; init; } = string.Empty;
    public DateTime FechaCreacion { get; init; }
}
