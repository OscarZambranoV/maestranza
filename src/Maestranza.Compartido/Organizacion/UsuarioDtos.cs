namespace Maestranza.Compartido.Organizacion;

public sealed class UsuarioListaItemDto
{
    public long IdUsuario { get; init; }
    public long? TenantId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string NombreCompleto { get; init; } = string.Empty;
    public string? Rut { get; init; }
    public string? Cargo { get; init; }
    public string? Telefono { get; init; }
    public string? Celular { get; init; }
    public int EsSuperAdmin { get; init; }
    public string EstadoUsuario { get; init; } = string.Empty;
    public int DebeCambiarPassword { get; init; }
    public DateTime? UltimoAcceso { get; init; }
    public string? DepartamentosNombres { get; init; }
    public string? RolesNombres { get; init; }
}

public sealed class UsuarioDetalleDto
{
    public long IdUsuario { get; init; }
    public long? TenantId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string NombreCompleto { get; init; } = string.Empty;
    public string? Rut { get; init; }
    public string? Cargo { get; init; }
    public string? Telefono { get; init; }
    public string? Celular { get; init; }
    public string? FotoUrl { get; init; }
    public string IdiomaPreferido { get; init; } = "es-CL";
    public string ZonaHoraria { get; init; } = "America/Santiago";
    public int EsSuperAdmin { get; init; }
    public string EstadoUsuario { get; init; } = string.Empty;
    public int DebeCambiarPassword { get; init; }
    public int Habilitado { get; init; }
    public DateTime? UltimoAcceso { get; init; }
    public IReadOnlyList<UsuarioDepartamentoItemDto> Departamentos { get; init; } = Array.Empty<UsuarioDepartamentoItemDto>();
    public IReadOnlyList<UsuarioRolItemDto> Roles { get; init; } = Array.Empty<UsuarioRolItemDto>();
}

public sealed class UsuarioDepartamentoItemDto
{
    public long IdDepartamento { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public int EsPrincipal { get; init; }
}

public sealed class UsuarioRolItemDto
{
    public long IdRol { get; init; }
    public string Nombre { get; init; } = string.Empty;
}
