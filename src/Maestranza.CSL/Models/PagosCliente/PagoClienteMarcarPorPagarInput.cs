using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.PagosCliente;

public sealed class PagoClienteMarcarPorPagarInput
{
    [Range(1, long.MaxValue)]
    public long IdFacturaCliente { get; set; }
}
