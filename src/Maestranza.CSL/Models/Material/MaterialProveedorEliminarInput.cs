using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Material;

public sealed class MaterialProveedorEliminarInput
{
    [Range(1, long.MaxValue)]
    public long Id { get; set; }

    [Range(1, long.MaxValue)]
    public long MaterialId { get; set; }
}
