using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.FormaPago;

public sealed class FormaPagoSaveInput
{
    public long IdFormaPago { get; set; }

    [StringLength(40)]
    public string Codigo { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    [Required]
    [StringLength(40)]
    public string Tipo { get; set; } = string.Empty;

    public int? DiasVencimiento { get; set; }

    public decimal? PorcentajeAnticipo { get; set; }

    public int? NumeroCuotas { get; set; }

    public int? IntervaloDiasCuotas { get; set; }

    public string? TextoPlantilla { get; set; }

    [Range(0, 9999)]
    public int Orden { get; set; }
}