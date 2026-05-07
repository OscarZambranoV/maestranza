using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Usuario;

public sealed class UsuarioEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdUsuario { get; set; }
}
