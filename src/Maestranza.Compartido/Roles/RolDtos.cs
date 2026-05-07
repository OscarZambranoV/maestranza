namespace Maestranza.Compartido.Roles;

public sealed class RolListaItemDto
{
    public long IdRol { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int EsAdminTenant { get; set; }
    public int EsRolSistema { get; set; }
    public int Activo { get; set; }
    public int TotalPermisos { get; set; }
    public int TotalScopeOwn { get; set; }
    public int TotalScopeDepartment { get; set; }
    public int TotalScopeTenant { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public sealed class RolDetalleDto
{
    public long IdRol { get; set; }
    public long TenantId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int EsAdminTenant { get; set; }
    public int EsRolSistema { get; set; }
    public int Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public sealed class RolPermisoDto
{
    public long IdPermiso { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Recurso { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Asignado { get; set; }
    public string Scope { get; set; } = "tenant";
}
