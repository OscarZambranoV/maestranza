namespace Maestranza.Compartido.Autenticacion;

public sealed class PasswordRecoveryTokenDto
{
    public int IdPasswordRecoveryToken { get; set; }
    public int IdUsuario { get; set; }
    public string Email { get; set; } = string.Empty;
    public int ActivoUsuario { get; set; }
    public int TieneEmpresasActivos { get; set; }
}


