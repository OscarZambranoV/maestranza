using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class UsuarioRepositorioNulo : IUsuarioRepositorio
{
    private static readonly IReadOnlyList<UsuarioListaItemDto> VacioLista = Array.Empty<UsuarioListaItemDto>();
    private static readonly IReadOnlyList<UsuarioDepartamentoItemDto> VacioDepts = Array.Empty<UsuarioDepartamentoItemDto>();
    private static readonly IReadOnlyList<UsuarioRolItemDto> VacioRoles = Array.Empty<UsuarioRolItemDto>();

    public Task<IReadOnlyList<UsuarioListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(VacioLista);

    public Task<UsuarioDetalleDto?> ObtenerPorTenantAsync(long idUsuario, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<UsuarioDetalleDto?>(null);

    public Task<bool> ExisteEmailOtroAsync(long? tenantId, string email, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteRutOtroAsync(long? tenantId, string? rut, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(UsuarioInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(UsuarioUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long idUsuario, long? tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> ActualizarPasswordAsync(long idUsuario, string passwordHash, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> ReemplazarDepartamentosAsync(long idUsuario, long tenantId, IEnumerable<UsuarioDepartamentoRow> filas, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> ReemplazarRolesAsync(long idUsuario, long tenantId, IEnumerable<UsuarioRolRow> filas, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<IReadOnlyList<UsuarioDepartamentoItemDto>> ListarDepartamentosAsync(long idUsuario, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(VacioDepts);

    public Task<IReadOnlyList<UsuarioRolItemDto>> ListarRolesAsync(long idUsuario, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(VacioRoles);

    public Task<int> CambiarEstadoAsync(long idUsuario, long tenantId, string estadoNuevo, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> ReiniciarIntentosAsync(long idUsuario, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
