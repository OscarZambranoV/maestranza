using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.CategoriaMaterial;

public sealed class CategoriaMaterialSaveInput
{
    public long IdCategoria { get; set; }

    [Required]
    [StringLength(160)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Codigo { get; set; }

    public string? Descripcion { get; set; }

    public long? CategoriaPadreId { get; set; }
}
