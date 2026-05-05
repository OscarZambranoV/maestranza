using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.PagosEmpresa;

public sealed class PagoEmpresaMarcarPagadaInput
{
    public int? IdFactura { get; set; }

    [Range(1, int.MaxValue)]
    public int IdEmpresa { get; set; }

    [Required]
    public DateOnly? Periodo { get; set; }

    public DateOnly? FechaPago { get; set; }

    [Required]
    [StringLength(20)]
    public string PlanPago { get; set; } = "MENSUAL";

    [StringLength(30)]
    public string MetodoPago { get; set; } = "TRANSFERENCIA";

    [StringLength(100)]
    public string? NumeroComprobante { get; set; }

    [StringLength(300)]
    public string? Observacion { get; set; }
}
