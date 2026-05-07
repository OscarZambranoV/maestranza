using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.CategoriaManoObra;

public sealed class CategoriaManoObraSaveInput
{
    public long IdCategoriaManoObra { get; set; }

    [Required]
    [StringLength(160)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(60)]
    public string? Codigo { get; set; }

    public string? Descripcion { get; set; }

    [Required]
    [StringLength(40)]
    public string ModoPago { get; set; } = string.Empty;

    [Range(0, double.MaxValue)]
    public decimal TarifaBase { get; set; }

    [StringLength(10)]
    public string Moneda { get; set; } = "CLP";
}
