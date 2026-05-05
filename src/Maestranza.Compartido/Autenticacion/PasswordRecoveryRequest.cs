namespace Maestranza.Compartido.Autenticacion;

public sealed class PasswordRecoveryRequest
{
    public string Email { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

