using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.UnidadMedida;

public sealed class UnidadMedidaSaveInput
{
    public long IdUnidadMedida { get; set; }

    [StringLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [StringLength(40)]
    public string Tipo { get; set; } = string.Empty;

    [Range(0, 10)]
    public int Decimales { get; set; } = 2;
}
