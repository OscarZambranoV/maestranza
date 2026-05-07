using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Rol;

public sealed class RolEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdRol { get; set; }
}
