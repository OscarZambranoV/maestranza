using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Giro;

public sealed class GiroEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdGiro { get; set; }
}
