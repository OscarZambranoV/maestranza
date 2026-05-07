namespace Maestranza.Compartido.Organizacion;

public sealed class DepartamentoListaItemDto
{
    public long IdDepartamento { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long? JefeDepartamentoId { get; init; }
    public string? JefeDepartamentoNombre { get; init; }
}
