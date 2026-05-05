namespace Maestranza.Compartido.Autenticacion;

public sealed class LoginAuthDto
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int DebeCambiarPassword { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public int EsSuperAdmin { get; set; }
}

