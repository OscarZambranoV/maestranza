using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.Compartido.Roles;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IRolServicio
{
    Task<IReadOnlyList<RolListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<RolDetalleDto?> ObtenerAsync(long idRol, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(RolGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idRol, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RolPermisoDto>> ListarPermisosAsync(long idRol, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<int>> GuardarPermisosAsync(RolPermisosGuardarParametros p, CancellationToken cancellationToken = default);
}

public sealed class RolGuardarParametros
{
    public long IdRol { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string? Codigo { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public int EsAdminTenant { get; init; }
    public int Activo { get; init; } = 1;
}

public sealed class RolPermisosGuardarParametros
{
    public long IdRol { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public IReadOnlyList<RolPermisoGuardarItem> Permisos { get; init; } = Array.Empty<RolPermisoGuardarItem>();
}

public sealed class RolPermisoGuardarItem
{
    public long IdPermiso { get; init; }
    public int Asignado { get; init; }
    public string? Scope { get; init; }
}

public sealed class RolServicio : IRolServicio
{
    private readonly IRolRepositorio _repository;
    private readonly IDbSession _session;

    public RolServicio(IRolRepositorio repository, IDbSession session)
    {
        _repository = repository;
        _session = session;
    }

    public Task<IReadOnlyList<RolListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repository.ListarPorTenantAsync(tenantId, cancellationToken);

    public Task<RolDetalleDto?> ObtenerAsync(long idRol, long tenantId, CancellationToken cancellationToken = default) =>
        idRol <= 0
            ? Task.FromResult<RolDetalleDto?>(null)
            : _repository.ObtenerPorTenantAsync(idRol, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(RolGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var nombre = (p.Nombre ?? string.Empty).Trim();
        var codigo = string.IsNullOrWhiteSpace(p.Codigo) ? null : p.Codigo.Trim().ToUpperInvariant();
        var descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim();
        var esAdminTenant = p.EsAdminTenant == 1 ? 1 : 0;
        var activo = p.Activo == 0 ? 0 : 1;

        if (p.TenantId <= 0)
        {
            return ResultadoServicio<long>.Fail("Empresa invalida.");
        }

        if (p.UsuarioAccion <= 0)
        {
            return ResultadoServicio<long>.Fail("Usuario accion invalido.");
        }

        if (nombre.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El nombre del rol es obligatorio.");
        }

        if (nombre.Length > 140)
        {
            return ResultadoServicio<long>.Fail("El nombre supera los 140 caracteres.");
        }

        if (codigo is { Length: > 80 })
        {
            return ResultadoServicio<long>.Fail("El codigo supera los 80 caracteres.");
        }

        long? excluirId = p.IdRol > 0 ? p.IdRol : null;
        if (await _repository.ExisteNombreOtroAsync(p.TenantId, nombre, excluirId, cancellationToken).ConfigureAwait(false))
        {
            return ResultadoServicio<long>.Fail("Ya existe un rol con ese nombre en esta empresa.");
        }

        if (p.IdRol > 0)
        {
            var actual = await _repository.ObtenerPorTenantAsync(p.IdRol, p.TenantId, cancellationToken).ConfigureAwait(false);
            if (actual is null)
            {
                return ResultadoServicio<long>.Fail("No se encontro el rol o no pertenece a esta empresa.");
            }

            if (actual.EsRolSistema == 1)
            {
                return ResultadoServicio<long>.Fail("No se puede editar directamente un rol de sistema.");
            }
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
            if (p.IdRol <= 0)
            {
                id = await _repository.InsertarAsync(new RolInsertRow
                {
                    TenantId = p.TenantId,
                    Codigo = codigo,
                    Nombre = nombre,
                    Descripcion = descripcion,
                    EsAdminTenant = esAdminTenant,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                var rows = await _repository.ActualizarAsync(new RolUpdateRow
                {
                    Id = p.IdRol,
                    TenantId = p.TenantId,
                    Codigo = codigo,
                    Nombre = nombre,
                    Descripcion = descripcion,
                    EsAdminTenant = esAdminTenant,
                    Activo = activo,
                    UsuarioModificacion = p.UsuarioAccion
                }, cancellationToken).ConfigureAwait(false);

                if (rows <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail("No se encontro el rol o ya no esta disponible.");
                }

                id = p.IdRol;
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
        long idRol,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        if (idRol <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        if (tenantId <= 0 || usuarioAccion <= 0)
        {
            return ResultadoServicio<bool>.Fail("Sesion invalida.");
        }

        var rol = await _repository.ObtenerPorTenantAsync(idRol, tenantId, cancellationToken).ConfigureAwait(false);
        if (rol is null)
        {
            return ResultadoServicio<bool>.Fail("No se encontro el rol o no pertenece a esta empresa.");
        }

        if (rol.EsRolSistema == 1)
        {
            return ResultadoServicio<bool>.Fail("No se puede eliminar un rol de sistema.");
        }

        if (rol.EsAdminTenant == 1)
        {
            return ResultadoServicio<bool>.Fail("No se puede eliminar un rol administrador del tenant.");
        }

        if (await _repository.EstaUsadoPorUsuarioRolAsync(idRol, tenantId, cancellationToken).ConfigureAwait(false))
        {
            return ResultadoServicio<bool>.Fail("No se puede eliminar el rol porque tiene usuarios asignados.");
        }

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            await _repository.DeshabilitarPermisosRolAsync(idRol, tenantId, usuarioAccion, cancellationToken).ConfigureAwait(false);
            var rows = await _repository.MarcarInhabilitadoAsync(idRol, tenantId, usuarioAccion, cancellationToken).ConfigureAwait(false);

            if (started)
            {
                _session.Commit();
            }

            return rows > 0
                ? ResultadoServicio<bool>.Ok(true)
                : ResultadoServicio<bool>.Fail("No se encontro el rol o no pertenece a esta empresa.");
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

    public async Task<IReadOnlyList<RolPermisoDto>> ListarPermisosAsync(long idRol, long tenantId, CancellationToken cancellationToken = default)
    {
        if (idRol <= 0 || tenantId <= 0)
        {
            return Array.Empty<RolPermisoDto>();
        }

        return await _repository.ListarPermisosPorRolAsync(idRol, tenantId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ResultadoServicio<int>> GuardarPermisosAsync(RolPermisosGuardarParametros p, CancellationToken cancellationToken = default)
    {
        if (p.IdRol <= 0)
        {
            return ResultadoServicio<int>.Fail("Rol invalido.");
        }

        if (p.TenantId <= 0 || p.UsuarioAccion <= 0)
        {
            return ResultadoServicio<int>.Fail("Sesion invalida.");
        }

        if (p.Permisos.Count == 0)
        {
            return ResultadoServicio<int>.Fail("No hay permisos disponibles para guardar.");
        }

        var rol = await _repository.ObtenerPorTenantAsync(p.IdRol, p.TenantId, cancellationToken).ConfigureAwait(false);
        if (rol is null)
        {
            return ResultadoServicio<int>.Fail("No se encontro el rol o no pertenece a esta empresa.");
        }

        if (rol.EsRolSistema == 1)
        {
            return ResultadoServicio<int>.Fail("No se pueden modificar permisos de un rol de sistema.");
        }

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            await _repository.DeshabilitarPermisosRolAsync(p.IdRol, p.TenantId, p.UsuarioAccion, cancellationToken).ConfigureAwait(false);

            var insertados = 0;
            var permisosAsignados = p.Permisos
                .Where(x => x.Asignado == 1 && x.IdPermiso > 0)
                .GroupBy(x => x.IdPermiso)
                .Select(g => g.Last())
                .ToList();

            foreach (var permiso in permisosAsignados)
            {
                insertados += await _repository.InsertarPermisoRolAsync(new RolPermisoInsertRow
                {
                    TenantId = p.TenantId,
                    RolId = p.IdRol,
                    PermisoId = permiso.IdPermiso,
                    Scope = NormalizarScope(permiso.Scope),
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken).ConfigureAwait(false);
            }

            if (started)
            {
                _session.Commit();
            }

            return ResultadoServicio<int>.Ok(insertados);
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

    private static string NormalizarScope(string? scope)
    {
        var normalizado = (scope ?? string.Empty).Trim().ToLowerInvariant();
        return normalizado is "own" or "department" or "tenant"
            ? normalizado
            : "tenant";
    }
}
