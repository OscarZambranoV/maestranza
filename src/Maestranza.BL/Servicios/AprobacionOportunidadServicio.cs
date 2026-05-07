using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IAprobacionOportunidadServicio
{
    Task<IReadOnlyList<EtapaAprobacionOportunidadDto>> ListarEtapasAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<EtapaAprobacionOportunidadDto?> ObtenerEtapaAsync(long tenantId, long idEtapa, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DepartamentoSelectorDto>> ListarDepartamentosAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RolSelectorDto>> ListarRolesAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarEtapaAsync(EtapaAprobacionOportunidadGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarEtapaAsync(long tenantId, long idEtapa, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class AprobacionOportunidadServicio : IAprobacionOportunidadServicio
{
    private readonly IAprobacionOportunidadRepositorio _repo;
    private readonly IDbSession _session;

    public AprobacionOportunidadServicio(IAprobacionOportunidadRepositorio repo, IDbSession session)
    {
        _repo = repo;
        _session = session;
    }

    public Task<IReadOnlyList<EtapaAprobacionOportunidadDto>> ListarEtapasAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repo.ListarEtapasAsync(tenantId, cancellationToken);

    public Task<EtapaAprobacionOportunidadDto?> ObtenerEtapaAsync(long tenantId, long idEtapa, CancellationToken cancellationToken = default) =>
        idEtapa <= 0 ? Task.FromResult<EtapaAprobacionOportunidadDto?>(null) : _repo.ObtenerEtapaAsync(tenantId, idEtapa, cancellationToken);

    public Task<IReadOnlyList<DepartamentoSelectorDto>> ListarDepartamentosAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repo.ListarDepartamentosAsync(tenantId, cancellationToken);

    public Task<IReadOnlyList<RolSelectorDto>> ListarRolesAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repo.ListarRolesAsync(tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarEtapaAsync(EtapaAprobacionOportunidadGuardarParametros p, CancellationToken cancellationToken = default)
    {
        if (p.Orden <= 0)
        {
            return ResultadoServicio<long>.Fail("El orden debe ser mayor a cero.");
        }

        if (p.DepartamentoId <= 0)
        {
            return ResultadoServicio<long>.Fail("Debe seleccionar el departamento aprobador.");
        }

        if (!await _repo.ExisteDepartamentoAsync(p.TenantId, p.DepartamentoId, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("El departamento no existe o no pertenece a la empresa actual.");
        }

        if (p.RolRequeridoId.HasValue && p.RolRequeridoId.Value > 0
            && !await _repo.ExisteRolAsync(p.TenantId, p.RolRequeridoId.Value, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("El rol requerido no existe o no pertenece a la empresa actual.");
        }

        if (await _repo.ExisteOrdenOtroAsync(p.TenantId, p.Orden, p.IdEtapa <= 0 ? null : p.IdEtapa, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe una etapa activa con ese orden.");
        }

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            long id;
            if (p.IdEtapa <= 0)
            {
                id = await _repo.InsertarEtapaAsync(p, cancellationToken);
            }
            else
            {
                var rows = await _repo.ActualizarEtapaAsync(p, cancellationToken);
                if (rows <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail("No se encontro la etapa o ya no esta disponible.");
                }

                id = p.IdEtapa;
            }

            if (started)
            {
                _session.Commit();
            }

            return ResultadoServicio<long>.Ok(id);
        }
        catch
        {
            if (started)
            {
                _session.Rollback();
            }

            throw;
        }
    }

    public async Task<ResultadoServicio<bool>> EliminarEtapaAsync(long tenantId, long idEtapa, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        if (idEtapa <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        var rows = await _repo.EliminarEtapaAsync(tenantId, idEtapa, usuarioAccion, cancellationToken);
        return rows > 0
            ? ResultadoServicio<bool>.Ok(true)
            : ResultadoServicio<bool>.Fail("No se encontro la etapa o no pertenece a esta empresa.");
    }
}
