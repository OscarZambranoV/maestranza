using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.UnidadMedida;

public sealed class UnidadMedidaEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdUnidadMedida { get; set; }
}
