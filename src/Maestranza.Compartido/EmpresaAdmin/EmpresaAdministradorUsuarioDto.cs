namespace Maestranza.Compartido.EmpresaAdmin;

/// <summary>Administrador del tenant con rol tipo admin empresa.</summary>
public sealed class EmpresaAdministradorUsuarioDto
{
    public int IdEmpresa { get; set; }
    public string NombreEmpresa { get; set; } = string.Empty;
    public long IdUsuario { get; set; }
    public string? Rut { get; set; }

    /// <summary>Primer segmento del nombre completo.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Resto del nombre completo.</summary>
    public string Apellido { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefono { get; set; }
}
