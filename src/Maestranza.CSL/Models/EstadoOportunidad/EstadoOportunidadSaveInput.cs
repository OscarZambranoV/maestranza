using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.EstadoOportunidad;

public sealed class EstadoOportunidadSaveInput
{
    public long IdEstado { get; set; }

    [Required]
    [StringLength(60)]
    public string Codigo { get; set; } = string.Empty;

    [Required]
    [StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [Range(0, 999999)]
    public int Orden { get; set; }

    public bool bEsEstadoSistema { get; set; }

    public bool bEsEstadoFinal { get; set; }

    [StringLength(30)]
    public string? Color { get; set; }

    public string? Descripcion { get; set; }
}
