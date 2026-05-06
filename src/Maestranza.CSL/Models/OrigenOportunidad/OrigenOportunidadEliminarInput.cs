using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.OrigenOportunidad;

public sealed class OrigenOportunidadEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdOrigen { get; set; }
}
