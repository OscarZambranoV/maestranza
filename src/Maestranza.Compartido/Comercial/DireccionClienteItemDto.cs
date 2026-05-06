namespace Maestranza.Compartido.Comercial;

public sealed class DireccionClienteItemDto
{
    public long IdDireccion { get; init; }
    public long IdCliente { get; init; }
    public string TipoDireccion { get; init; } = string.Empty;
    public string? Calle { get; init; }
    public string? Numero { get; init; }
    public string? Departamento { get; init; }
    public string? Region { get; init; }
    public string? Comuna { get; init; }
    public string Pais { get; init; } = "Chile";
    public int EsPrincipal { get; init; }
    public string? Notas { get; init; }
}
