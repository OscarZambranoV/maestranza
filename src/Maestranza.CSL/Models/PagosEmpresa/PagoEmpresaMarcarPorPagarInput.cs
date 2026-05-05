using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.PagosEmpresa;

public sealed class PagoEmpresaMarcarPorPagarInput
{
    public int? IdFactura { get; set; }

    [Range(1, int.MaxValue)]
    public int IdEmpresa { get; set; }

    [Required]
    public DateOnly? Periodo { get; set; }
}
