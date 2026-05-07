using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IDepartamentoServicio
{
    Task<IReadOnlyList<DepartamentoListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<DepartamentoListaItemDto?> ObtenerAsync(long idDepartamento, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(DepartamentoGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idDepartamento, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class DepartamentoGuardarParametros
{
    public long IdDepartamento { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long? JefeDepartamentoId { get; init; }
}

public sealed class DepartamentoServicio : IDepartamentoServicio
{
    private readonly IDepartamentoRepositorio _repository;
    private readonly IDbSession _session;

    public DepartamentoServicio(IDepartamentoRepositorio repository, IDbSession session)
    {
        _repository = repository;
        _session = session;
    }

    public Task<IReadOnlyList<DepartamentoListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repository.ListarPorTenantAsync(tenantId, cancellationToken);

    public Task<DepartamentoListaItemDto?> ObtenerAsync(long idDepartamento, long tenantId, CancellationToken cancellationToken = default) =>
        idDepartamento <= 0
            ? Task.FromResult<DepartamentoListaItemDto?>(null)
            : _repository.ObtenerPorTenantAsync(idDepartamento, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(DepartamentoGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var codigo = (p.Codigo ?? string.Empty).Trim().ToUpperInvariant();
        var nombre = (p.Nombre ?? string.Empty).Trim();

        if (nombre.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El nombre del departamento es obligatorio.");
        }

        if (nombre.Length > 140)
        {
            return ResultadoServicio<long>.Fail("El nombre supera los 140 caracteres.");
        }

        if (codigo.Length > 40)
        {
            return ResultadoServicio<long>.Fail("El codigo supera los 40 caracteres.");
        }

        var descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim();

        if (await _repository.ExisteNombreOtroAsync(p.TenantId, nombre, p.IdDepartamento > 0 ? p.IdDepartamento : null, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe un departamento con ese nombre en esta empresa.");
        }

        if (codigo.Length > 0 && await _repository.ExisteCodigoOtroAsync(p.TenantId, codigo, p.IdDepartamento > 0 ? p.IdDepartamento : null, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe un departamento con ese codigo en esta empresa.");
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
            if (p.IdDepartamento <= 0)
            {
                id = await _repository.InsertarAsync(new DepartamentoInsertRow
                {
                    TenantId = p.TenantId,
                    Codigo = codigo,
                    Nombre = nombre,
                    Descripcion = descripcion,
                    JefeDepartamentoId = p.JefeDepartamentoId,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);
            }
            else
            {
                var rows = await _repository.ActualizarAsync(new DepartamentoUpdateRow
                {
                    Id = p.IdDepartamento,
                    TenantId = p.TenantId,
                    Codigo = codigo,
                    Nombre = nombre,
                    Descripcion = descripcion,
                    JefeDepartamentoId = p.JefeDepartamentoId,
                    UsuarioModificacion = p.UsuarioAccion
                }, cancellationToken);

                if (rows <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail("No se encontro el departamento o ya no esta disponible.");
                }

                id = p.IdDepartamento;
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

    public async Task<ResultadoServicio<bool>> EliminarAsync(
        long idDepartamento,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        if (idDepartamento <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        var depto = await _repository.ObtenerPorTenantAsync(idDepartamento, tenantId, cancellationToken);
        if (depto is null)
        {
            return ResultadoServicio<bool>.Fail("No se encontro el departamento o no pertenece a esta empresa.");
        }

        if (await _repository.EstaUsadoPorUsuarioDepartamentoAsync(idDepartamento, tenantId, cancellationToken))
        {
            return ResultadoServicio<bool>.Fail("No se puede eliminar el departamento porque tiene usuarios asignados.");
        }

        var rows = await _repository.MarcarInhabilitadoAsync(idDepartamento, tenantId, usuarioAccion, cancellationToken);
        return rows > 0
            ? ResultadoServicio<bool>.Ok(true)
            : ResultadoServicio<bool>.Fail("No se encontro el departamento o no pertenece a esta empresa.");
    }
}
