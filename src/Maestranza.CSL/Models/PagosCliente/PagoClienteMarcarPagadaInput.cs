using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.PagosCliente;

public sealed class PagoClienteMarcarPagadaInput
{
    [Range(1, long.MaxValue)]
    public long IdFacturaCliente { get; set; }

    public DateOnly? FechaPago { get; set; }

    [Required]
    [StringLength(30)]
    public string MetodoPago { get; set; } = "TRANSFERENCIA";

    [StringLength(160)]
    public string? ReferenciaPago { get; set; }

    [StringLength(500)]
    public string? NotasPago { get; set; }

    [Range(0.01, 999_999_999_999.99)]
    public decimal? MontoPagado { get; set; }
}
