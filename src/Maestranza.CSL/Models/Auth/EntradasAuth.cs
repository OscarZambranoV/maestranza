using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Auth;

public sealed class SeleccionEmpresaInput
{
    [Range(1, int.MaxValue)]
    public int IdEmpresa { get; set; }

    [StringLength(200)]
    public string Nombre { get; set; } = string.Empty;
}

public sealed class PasswordRecoveryInput
{
    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;
}

public sealed class PasswordResetInput
{
    [Required]
    [StringLength(400)]
    public string Token { get; set; } = string.Empty;

    [Required]
    [StringLength(255)]
    public string Password { get; set; } = string.Empty;
}
