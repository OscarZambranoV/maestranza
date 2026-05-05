namespace Maestranza.Compartido.Autenticacion;

public sealed class PasswordRecoveryEmailModel
{
    public string UserEmail { get; set; } = string.Empty;
    public string ResetUrl { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; }
}

