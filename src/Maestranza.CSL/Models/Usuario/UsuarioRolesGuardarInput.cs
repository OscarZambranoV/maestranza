using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Usuario;

public sealed class UsuarioRolesGuardarInput
{
    [Range(1, long.MaxValue)]
    public long IdUsuario { get; set; }

    public List<UsuarioRolInput> Roles { get; set; } = new();
}

public sealed class UsuarioRolInput
{
    [Range(1, long.MaxValue)]
    public long RolId { get; set; }
}
