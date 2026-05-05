namespace Maestranza.Compartido.Comercial;

/// <summary>
/// Solo lectura de columnas económicas necesarias para recalcular márgenes en BL
/// sin exponer esa lógica en capas externas (ver propuestabd.md §11 «Oportunidad»).
/// </summary>
public sealed class OportunidadEconomicoSnapshot
{
    public decimal? MontoEstimadoCliente { get; init; }

    public decimal? CostoEstimadoInterno { get; init; }

    public string? Moneda { get; init; }
}
