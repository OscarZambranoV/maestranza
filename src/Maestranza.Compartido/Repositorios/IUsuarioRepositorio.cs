using Maestranza.Compartido.Organizacion;

namespace Maestranza.Compartido.Repositorios;

public interface IUsuarioRepositorio
{
    Task<IReadOnlyList<UsuarioListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<UsuarioDetalleDto?> ObtenerPorTenantAsync(long idUsuario, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteEmailOtroAsync(long? tenantId, string email, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> ExisteRutOtroAsync(long? tenantId, string? rut, long? excluirId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(UsuarioInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(UsuarioUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long idUsuario, long? tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);

    Task<int> ActualizarPasswordAsync(long idUsuario, string passwordHash, CancellationToken cancellationToken = default);

    Task<int> ReemplazarDepartamentosAsync(long idUsuario, long tenantId, IEnumerable<UsuarioDepartamentoRow> filas, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<int> ReemplazarRolesAsync(long idUsuario, long tenantId, IEnumerable<UsuarioRolRow> filas, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UsuarioDepartamentoItemDto>> ListarDepartamentosAsync(long idUsuario, long tenantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UsuarioRolItemDto>> ListarRolesAsync(long idUsuario, long tenantId, CancellationToken cancellationToken = default);

    Task<int> CambiarEstadoAsync(long idUsuario, long tenantId, string estadoNuevo, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<int> ReiniciarIntentosAsync(long idUsuario, CancellationToken cancellationToken = default);
}

public sealed class UsuarioInsertRow
{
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
    public string PasswordHash { get; init; } = string.Empty;
    public int DebeCambiarPassword { get; init; } = 1;
    public int EsSuperAdmin { get; init; }
    public string EstadoUsuario { get; init; } = "Activo";
    public long UsuarioCreacion { get; init; }
}

public sealed class UsuarioUpdateRow
{
    public long Id { get; init; }
    public long? TenantId { get; init; }
    public string Email { get; init; } = string.Empty;
    public string NombreCompleto { get; init; } = string.Empty;
    public string? Rut { get; init; }
    public string? Cargo { get; init; }
    public string? Telefono { get; init; }
    public string? Celular { get; init; }
    public string IdiomaPreferido { get; init; } = "es-CL";
    public string ZonaHoraria { get; init; } = "America/Santiago";
    public int EsSuperAdmin { get; init; }
    public string EstadoUsuario { get; init; } = "Activo";
    public int DebeCambiarPassword { get; init; }
    public long UsuarioModificacion { get; init; }
}

public sealed class UsuarioDepartamentoRow
{
    public long DepartamentoId { get; init; }
    public int EsPrincipal { get; init; }
}

public sealed class UsuarioRolRow
{
    public long RolId { get; init; }
}
