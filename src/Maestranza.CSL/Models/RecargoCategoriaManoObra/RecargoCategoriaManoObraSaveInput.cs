using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.RecargoCategoriaManoObra;

public sealed class RecargoCategoriaManoObraSaveInput
{
    public long IdRecargo { get; set; }

    [Range(1, long.MaxValue)]
    public long CategoriaManoObraId { get; set; }

    [Required]
    [StringLength(160)]
    public string Nombre { get; set; } = string.Empty;

    [Range(0, 9999999)]
    public decimal Porcentaje { get; set; }

    public string? Descripcion { get; set; }

    public bool EsAutomatico { get; set; }
}