namespace Maestranza.Compartido.Autenticacion;

public sealed class PasswordResetRequest
{
    public string Token { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

