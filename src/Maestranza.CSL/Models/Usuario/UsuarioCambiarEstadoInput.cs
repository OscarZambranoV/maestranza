using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Usuario;

public sealed class UsuarioCambiarEstadoInput
{
    [Range(1, long.MaxValue)]
    public long IdUsuario { get; set; }

    [Required]
    [StringLength(40)]
    public string EstadoNuevo { get; set; } = string.Empty;
}
