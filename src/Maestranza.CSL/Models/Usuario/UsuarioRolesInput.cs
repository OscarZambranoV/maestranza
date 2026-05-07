using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Usuario;

public sealed class UsuarioRolesInput
{
    [Range(1, long.MaxValue)]
    public long IdUsuario { get; set; }

    public List<UsuarioRolItemInput> Roles { get; set; } = new();
}

public sealed class UsuarioRolItemInput
{
    [Range(1, long.MaxValue)]
    public long RolId { get; set; }
}
