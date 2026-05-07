using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class DepartamentoRepositorioNulo : IDepartamentoRepositorio
{
    private static readonly IReadOnlyList<DepartamentoListaItemDto> Vacio = Array.Empty<DepartamentoListaItemDto>();

    public Task<IReadOnlyList<DepartamentoListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);

    public Task<DepartamentoListaItemDto?> ObtenerPorTenantAsync(long idDepartamento, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<DepartamentoListaItemDto?>(null);

    public Task<bool> ExisteNombreOtroAsync(long tenantId, string nombre, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> EstaUsadoPorUsuarioDepartamentoAsync(long idDepartamento, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(DepartamentoInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(DepartamentoUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long idDepartamento, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
