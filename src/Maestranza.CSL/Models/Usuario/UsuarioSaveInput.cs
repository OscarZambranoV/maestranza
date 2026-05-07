using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Usuario;

public sealed class UsuarioSaveInput
{
    public long IdUsuario { get; set; }

    [Required]
    [StringLength(180)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(220)]
    public string NombreCompleto { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Rut { get; set; }

    [StringLength(160)]
    public string? Cargo { get; set; }

    [StringLength(60)]
    public string? Telefono { get; set; }

    [StringLength(60)]
    public string? Celular { get; set; }

    public string? PasswordInicial { get; set; }

    [StringLength(40)]
    public string EstadoUsuario { get; set; } = "Activo";

    [Range(0, 1)]
    public int EsSuperAdmin { get; set; }

    [Range(0, 1)]
    public int DebeCambiarPassword { get; set; } = 1;

    public string IdiomaPreferido { get; set; } = "es-CL";

    public string ZonaHoraria { get; set; } = "America/Santiago";
}
