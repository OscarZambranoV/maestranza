namespace Maestranza.Compartido.Autenticacion;

public sealed class PasswordRecoverySettings
{
    public int TokenExpirationMinutes { get; set; } = 30;
}

