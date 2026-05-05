namespace Maestranza.Compartido.Autenticacion;

public sealed class LoginResultDto
{
    public int IdUsuario { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int DebeCambiarPassword { get; set; }
    public int EsSuperAdmin { get; set; }
    public IReadOnlyList<LoginEmpresaDto> Empresas { get; set; } = Array.Empty<LoginEmpresaDto>();
}


