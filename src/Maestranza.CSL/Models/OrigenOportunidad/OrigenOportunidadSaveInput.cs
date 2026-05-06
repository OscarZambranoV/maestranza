using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.OrigenOportunidad;

public sealed class OrigenOportunidadSaveInput
{
    public long IdOrigen { get; set; }

    [Required]
    [StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }
}
