using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.FormaPago;

public sealed class FormaPagoEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdFormaPago { get; set; }
}