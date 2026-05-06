namespace Maestranza.Compartido.Autenticacion;

public sealed class LoginEmpresaDto
{
    public int IdEmpresa { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public int EsAdminEmpresa { get; set; }
    public string? NombrePlan { get; set; }
    public string? EstadoSuscripcion { get; set; }
    public int PuedeOperar { get; set; }
    public string? MotivoBloqueo { get; set; }

    public decimal MontoMensualSuscripcion { get; set; }

    public int? LimiteUsuarios { get; set; }

    /// <summary>Usuarios del tenant habilitados y no super admin.</summary>
    public int UsuariosHabilitadosTenant { get; set; }
}


