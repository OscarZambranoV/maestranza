using System.ComponentModel.DataAnnotations;

namespace Maestranza.Compartido.Autenticacion;

public sealed class LoginRequest
{
    [Required]
    [StringLength(150)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(255)]
    public string Password { get; set; } = string.Empty;

    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

