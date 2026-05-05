namespace Maestranza.Compartido.Autenticacion;

public sealed class PasswordRecoveryTokenValidationDto
{
    public int IdPasswordRecoveryToken { get; set; }
    public int IdUsuario { get; set; }
    public string Email { get; set; } = string.Empty;
    public DateTime FechaExpiracion { get; set; }
    public int Usado { get; set; }
    public int ActivoUsuario { get; set; }
}

