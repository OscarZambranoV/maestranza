using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Material;

public sealed class MaterialEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdMaterial { get; set; }
}
