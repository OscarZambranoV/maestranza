namespace Maestranza.Compartido.Autenticacion;

public sealed class AuthSessionStatusDto
{
    public int IdUsuario { get; set; }
    public int Activo { get; set; }
    public int EsSuperAdmin { get; set; }
}

