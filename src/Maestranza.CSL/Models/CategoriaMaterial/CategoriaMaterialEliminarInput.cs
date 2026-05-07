using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.CategoriaMaterial;

public sealed class CategoriaMaterialEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdCategoria { get; set; }
}
