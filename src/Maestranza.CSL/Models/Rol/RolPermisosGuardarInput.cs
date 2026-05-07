using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Rol;

public sealed class RolPermisosGuardarInput
{
    [Range(1, long.MaxValue)]
    public long IdRol { get; set; }

    public List<RolPermisoInput> Permisos { get; set; } = new();
}

public sealed class RolPermisoInput
{
    [Range(1, long.MaxValue)]
    public long IdPermiso { get; set; }

    [Range(0, 1)]
    public int Asignado { get; set; }

    [StringLength(20)]
    public string? Scope { get; set; }
}
