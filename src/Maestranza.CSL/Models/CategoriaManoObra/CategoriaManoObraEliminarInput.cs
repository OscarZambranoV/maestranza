using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.CategoriaManoObra;

public sealed class CategoriaManoObraEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdCategoriaManoObra { get; set; }
}
