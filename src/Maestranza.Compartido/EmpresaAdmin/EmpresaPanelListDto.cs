namespace Maestranza.Compartido.EmpresaAdmin;

/// <summary>Fila para el panel de empresas (multitenant).</summary>
public sealed class EmpresaPanelListDto
{
    public int IdEmpresa { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string? Rut { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? LogoUrl { get; set; }
    public int EsAdminEmpresa { get; set; }
    public string? NombrePlan { get; set; }
    public string? EstadoSuscripcion { get; set; }
    public int PuedeOperar { get; set; }
    public string? MotivoBloqueo { get; set; }
    public decimal MontoMensualSuscripcion { get; set; }
    public int? LimiteUsuarios { get; set; }
    public int UsuariosHabilitadosTenant { get; set; }

    /// <summary>Habilitacion en catalogo tenant: 1 activo, 0 suspendido.</summary>
    public int Activo { get; set; }
}
