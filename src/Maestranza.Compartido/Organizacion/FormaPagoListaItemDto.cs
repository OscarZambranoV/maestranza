namespace Maestranza.Compartido.Organizacion;

public sealed class FormaPagoListaItemDto
{
    public long IdFormaPago { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string Tipo { get; init; } = string.Empty;
    public int? DiasVencimiento { get; init; }
    public decimal? PorcentajeAnticipo { get; init; }
    public int? NumeroCuotas { get; init; }
    public int? IntervaloDiasCuotas { get; init; }
    public string? TextoPlantilla { get; init; }
    public int Orden { get; init; }
    public bool EsFormaSistema { get; init; }
    public bool Habilitado { get; init; }
}