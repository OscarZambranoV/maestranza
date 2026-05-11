using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.RecargoCategoriaManoObra;

public sealed class RecargoCategoriaManoObraEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdRecargo { get; set; }
}