using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Rol;

public sealed class RolSaveInput
{
    public long IdRol { get; set; }

    [StringLength(80)]
    public string? Codigo { get; set; }

    [Required]
    [StringLength(140)]
    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    [Range(0, 1)]
    public int EsAdminTenant { get; set; }

    [Range(0, 1)]
    public int Activo { get; set; } = 1;
}
