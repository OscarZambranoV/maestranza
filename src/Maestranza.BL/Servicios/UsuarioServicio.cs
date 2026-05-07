using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IUsuarioServicio
{
    Task<IReadOnlyList<UsuarioListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<UsuarioDetalleDto?> ObtenerAsync(long idUsuario, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(UsuarioGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idUsuario, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> CambiarEstadoAsync(long idUsuario, long tenantId, string estadoNuevo, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> ReiniciarPasswordAsync(long idUsuario, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> GuardarDepartamentosAsync(long idUsuario, long tenantId, long usuarioAccion, List<UsuarioDepartamentoGuardarItem> departamentos, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> GuardarRolesAsync(long idUsuario, long tenantId, long usuarioAccion, List<UsuarioRolGuardarItem> roles, CancellationToken cancellationToken = default);
}

public sealed class UsuarioGuardarParametros
{
    public long IdUsuario { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Email { get; init; } = string.Empty;
    public string NombreCompleto { get; init; } = string.Empty;
    public string? Rut { get; init; }
    public string? Cargo { get; init; }
    public string? Telefono { get; init; }
    public string? Celular { get; init; }
    public string? Password { get; init; }
    public string EstadoUsuario { get; init; } = "Activo";
    public int EsSuperAdmin { get; init; }
    public string IdiomaPreferido { get; init; } = "es-CL";
    public string ZonaHoraria { get; init; } = "America/Santiago";
}

public sealed class UsuarioDepartamentoGuardarItem
{
    public long DepartamentoId { get; init; }
    public int EsPrincipal { get; init; }
}

public sealed class UsuarioRolGuardarItem
{
    public long RolId { get; init; }
}

public sealed class UsuarioServicio : IUsuarioServicio
{
    private readonly IUsuarioRepositorio _repository;
    private readonly IDbSession _session;
    private static readonly HashSet<string> EstadosValidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "Invitado", "Activo", "Bloqueado", "Suspendido"
    };

    public UsuarioServicio(IUsuarioRepositorio repository, IDbSession session)
    {
        _repository = repository;
        _session = session;
    }

    public Task<IReadOnlyList<UsuarioListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repository.ListarPorTenantAsync(tenantId, cancellationToken);

    public Task<UsuarioDetalleDto?> ObtenerAsync(long idUsuario, long tenantId, CancellationToken cancellationToken = default) =>
        idUsuario <= 0
            ? Task.FromResult<UsuarioDetalleDto?>(null)
            : _repository.ObtenerPorTenantAsync(idUsuario, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(UsuarioGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var email = (p.Email ?? string.Empty).Trim();
        var nombre = (p.NombreCompleto ?? string.Empty).Trim();
        var rut = string.IsNullOrWhiteSpace(p.Rut) ? null : p.Rut.Trim();
        var cargo = string.IsNullOrWhiteSpace(p.Cargo) ? null : p.Cargo.Trim();
        var telefono = string.IsNullOrWhiteSpace(p.Telefono) ? null : p.Telefono.Trim();
        var celular = string.IsNullOrWhiteSpace(p.Celular) ? null : p.Celular.Trim();

        if (p.TenantId <= 0)
        {
            return ResultadoServicio<long>.Fail("Empresa invalida.");
        }

        if (p.UsuarioAccion <= 0)
        {
            return ResultadoServicio<long>.Fail("Usuario accion invalido.");
        }

        if (email.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El email es obligatorio.");
        }

        if (email.Length > 180)
        {
            return ResultadoServicio<long>.Fail("El email supera los 180 caracteres.");
        }

        if (nombre.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El nombre completo es obligatorio.");
        }

        if (nombre.Length > 220)
        {
            return ResultadoServicio<long>.Fail("El nombre supera los 220 caracteres.");
        }

        if (!EstadosValidos.Contains(p.EstadoUsuario))
        {
            return ResultadoServicio<long>.Fail("Estado de usuario invalido.");
        }

        if (await _repository.ExisteEmailOtroAsync(p.TenantId, email, p.IdUsuario > 0 ? p.IdUsuario : null, cancellationToken).ConfigureAwait(false))
        {
            return ResultadoServicio<long>.Fail("Ya existe un usuario con ese email en esta empresa.");
        }

        if (rut is not null && await _repository.ExisteRutOtroAsync(p.TenantId, rut, p.IdUsuario > 0 ? p.IdUsuario : null, cancellationToken).ConfigureAwait(false))
        {
            return ResultadoServicio<long>.Fail("Ya existe un usuario con ese RUT en esta empresa.");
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
            if (p.IdUsuario <= 0)
            {
                var password = string.IsNullOrWhiteSpace(p.Password) ? email : p.Password;
                var hash = BCrypt.Net.BCrypt.HashPassword(password);

                id = await _repository.InsertarAsync(new UsuarioInsertRow
                {
                    TenantId = p.TenantId,
                    Email = email,
                    NombreCompleto = nombre,
                    Rut = rut,
                    Cargo = cargo,
                    Telefono = telefono,
                    Celular = celular,
                    PasswordHash = hash,
                    EstadoUsuario = p.EstadoUsuario,
                    DebeCambiarPassword = 1,
                    EsSuperAdmin = p.EsSuperAdmin,
                    IdiomaPreferido = p.IdiomaPreferido,
                    ZonaHoraria = p.ZonaHoraria,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                var rows = await _repository.ActualizarAsync(new UsuarioUpdateRow
                {
                    Id = p.IdUsuario,
                    TenantId = p.TenantId,
                    Email = email,
                    NombreCompleto = nombre,
                    Rut = rut,
                    Cargo = cargo,
                    Telefono = telefono,
                    Celular = celular,
                    IdiomaPreferido = p.IdiomaPreferido,
                    ZonaHoraria = p.ZonaHoraria,
                    EsSuperAdmin = p.EsSuperAdmin,
                    EstadoUsuario = p.EstadoUsuario,
                    DebeCambiarPassword = 0,
                    UsuarioModificacion = p.UsuarioAccion
                }, cancellationToken).ConfigureAwait(false);

                if (rows <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail("No se encontro el usuario o ya no esta disponible.");
                }

                id = p.IdUsuario;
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

    public async Task<ResultadoServicio<bool>> EliminarAsync(long idUsuario, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        if (idUsuario <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        if (tenantId <= 0 || usuarioAccion <= 0)
        {
            return ResultadoServicio<bool>.Fail("Sesion invalida.");
        }

        var usuario = await _repository.ObtenerPorTenantAsync(idUsuario, tenantId, cancellationToken).ConfigureAwait(false);
        if (usuario is null)
        {
            return ResultadoServicio<bool>.Fail("No se encontro el usuario o no pertenece a esta empresa.");
        }

        if (idUsuario == usuarioAccion)
        {
            return ResultadoServicio<bool>.Fail("No puede eliminar su propio usuario.");
        }

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            await _repository.ReemplazarDepartamentosAsync(idUsuario, tenantId, Array.Empty<UsuarioDepartamentoRow>(), usuarioAccion, cancellationToken).ConfigureAwait(false);
            await _repository.ReemplazarRolesAsync(idUsuario, tenantId, Array.Empty<UsuarioRolRow>(), usuarioAccion, cancellationToken).ConfigureAwait(false);
            var rows = await _repository.MarcarInhabilitadoAsync(idUsuario, tenantId, usuarioAccion, cancellationToken).ConfigureAwait(false);

            if (started)
            {
                _session.Commit();
            }

            return rows > 0
                ? ResultadoServicio<bool>.Ok(true)
                : ResultadoServicio<bool>.Fail("No se encontro el usuario o no pertenece a esta empresa.");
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

    public async Task<ResultadoServicio<bool>> CambiarEstadoAsync(long idUsuario, long tenantId, string estadoNuevo, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        if (idUsuario <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        if (!EstadosValidos.Contains(estadoNuevo))
        {
            return ResultadoServicio<bool>.Fail("Estado de usuario invalido.");
        }

        var usuario = await _repository.ObtenerPorTenantAsync(idUsuario, tenantId, cancellationToken).ConfigureAwait(false);
        if (usuario is null)
        {
            return ResultadoServicio<bool>.Fail("No se encontro el usuario o no pertenece a esta empresa.");
        }

        var rows = await _repository.CambiarEstadoAsync(idUsuario, tenantId, estadoNuevo, usuarioAccion, cancellationToken).ConfigureAwait(false);
        return rows > 0
            ? ResultadoServicio<bool>.Ok(true)
            : ResultadoServicio<bool>.Fail("No se pudo cambiar el estado del usuario.");
    }

    public async Task<ResultadoServicio<bool>> ReiniciarPasswordAsync(long idUsuario, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        if (idUsuario <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        var usuario = await _repository.ObtenerPorTenantAsync(idUsuario, tenantId, cancellationToken).ConfigureAwait(false);
        if (usuario is null)
        {
            return ResultadoServicio<bool>.Fail("No se encontro el usuario o no pertenece a esta empresa.");
        }

        var nuevaClave = usuario.Email;
        var hash = BCrypt.Net.BCrypt.HashPassword(nuevaClave);

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            await _repository.ActualizarPasswordAsync(idUsuario, hash, cancellationToken).ConfigureAwait(false);
            await _repository.ReiniciarIntentosAsync(idUsuario, cancellationToken).ConfigureAwait(false);

            if (started)
            {
                _session.Commit();
            }

            return ResultadoServicio<bool>.Ok(true);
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

    public async Task<ResultadoServicio<bool>> GuardarDepartamentosAsync(long idUsuario, long tenantId, long usuarioAccion, List<UsuarioDepartamentoGuardarItem> departamentos, CancellationToken cancellationToken = default)
    {
        if (idUsuario <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        var usuario = await _repository.ObtenerPorTenantAsync(idUsuario, tenantId, cancellationToken).ConfigureAwait(false);
        if (usuario is null)
        {
            return ResultadoServicio<bool>.Fail("No se encontro el usuario o no pertenece a esta empresa.");
        }

        var filas = departamentos.Select(d => new UsuarioDepartamentoRow
        {
            DepartamentoId = d.DepartamentoId,
            EsPrincipal = d.EsPrincipal
        }).ToList();

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            await _repository.ReemplazarDepartamentosAsync(idUsuario, tenantId, filas, usuarioAccion, cancellationToken).ConfigureAwait(false);

            if (started)
            {
                _session.Commit();
            }

            return ResultadoServicio<bool>.Ok(true);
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

    public async Task<ResultadoServicio<bool>> GuardarRolesAsync(long idUsuario, long tenantId, long usuarioAccion, List<UsuarioRolGuardarItem> roles, CancellationToken cancellationToken = default)
    {
        if (idUsuario <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        var usuario = await _repository.ObtenerPorTenantAsync(idUsuario, tenantId, cancellationToken).ConfigureAwait(false);
        if (usuario is null)
        {
            return ResultadoServicio<bool>.Fail("No se encontro el usuario o no pertenece a esta empresa.");
        }

        var filas = roles.Select(r => new UsuarioRolRow
        {
            RolId = r.RolId
        }).ToList();

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            await _repository.ReemplazarRolesAsync(idUsuario, tenantId, filas, usuarioAccion, cancellationToken).ConfigureAwait(false);

            if (started)
            {
                _session.Commit();
            }

            return ResultadoServicio<bool>.Ok(true);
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
}
