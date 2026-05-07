using Dapper;
using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class UsuarioRepositorio : IUsuarioRepositorio
{
    private readonly IDbSession _session;

    public UsuarioRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<UsuarioListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                u.""Id"" AS IdUsuario,
                u.""TenantId"",
                u.""Email"",
                u.""NombreCompleto"",
                u.""Rut"",
                u.""Cargo"",
                u.""Telefono"",
                u.""Celular"",
                COALESCE(u.""bEsSuperAdmin"", 0) AS EsSuperAdmin,
                u.""EstadoUsuario"",
                COALESCE(u.""bDebeCambiarPassword"", 1) AS DebeCambiarPassword,
                u.""UltimoAcceso"",
                dp_agg.nombres AS DepartamentosNombres,
                roles_agg.nombres AS RolesNombres
            FROM public.""Usuario"" u
            LEFT JOIN LATERAL (
                SELECT STRING_AGG(d.""Nombre"", ', ' ORDER BY d.""Nombre"") AS nombres
                FROM public.""UsuarioDepartamento"" ud
                INNER JOIN public.""Departamento"" d
                    ON d.""Id"" = ud.""DepartamentoId""
                   AND COALESCE(d.""bHabilitado"", 1) = 1
                WHERE ud.""UsuarioId"" = u.""Id""
                  AND COALESCE(ud.""TenantId"", @TenantId) = @TenantId
                  AND COALESCE(ud.""bHabilitado"", 1) = 1
            ) dp_agg ON TRUE
            LEFT JOIN LATERAL (
                SELECT STRING_AGG(r.""Nombre"", ', ' ORDER BY r.""Nombre"") AS nombres
                FROM public.""UsuarioRol"" ur2
                INNER JOIN public.""Rol"" r
                    ON r.""Id"" = ur2.""RolId""
                   AND COALESCE(r.""TenantId"", ur2.""TenantId"") = ur2.""TenantId""
                   AND COALESCE(r.""bHabilitado"", 1) = 1
                WHERE ur2.""UsuarioId"" = u.""Id""
                  AND COALESCE(ur2.""TenantId"", @TenantId) = @TenantId
                  AND COALESCE(ur2.""bHabilitado"", 1) = 1
            ) roles_agg ON TRUE
            WHERE (u.""TenantId"" = @TenantId OR (u.""bEsSuperAdmin"" = 1 AND u.""TenantId"" IS NULL))
              AND COALESCE(u.""bHabilitado"", 1) = 1
            ORDER BY u.""NombreCompleto"" ASC";

        var rows = await _session.Connection.QueryAsync<UsuarioListaItemDto>(
            sql,
            new { TenantId = tenantId },
            _session.Transaction);
        return rows.ToList();
    }

    public async Task<UsuarioDetalleDto?> ObtenerPorTenantAsync(long idUsuario, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                u.""Id"" AS IdUsuario,
                u.""TenantId"",
                u.""Email"",
                u.""NombreCompleto"",
                u.""Rut"",
                u.""Cargo"",
                u.""Telefono"",
                u.""Celular"",
                u.""FotoUrl"",
                COALESCE(u.""IdiomaPreferido"", 'es-CL') AS IdiomaPreferido,
                COALESCE(u.""ZonaHoraria"", 'America/Santiago') AS ZonaHoraria,
                COALESCE(u.""bEsSuperAdmin"", 0) AS EsSuperAdmin,
                u.""EstadoUsuario"",
                COALESCE(u.""bDebeCambiarPassword"", 1) AS DebeCambiarPassword,
                COALESCE(u.""bHabilitado"", 1) AS Habilitado,
                u.""UltimoAcceso""
            FROM public.""Usuario"" u
            WHERE u.""Id"" = @Id
              AND (u.""TenantId"" = @TenantId OR (u.""bEsSuperAdmin"" = 1 AND u.""TenantId"" IS NULL))
              AND COALESCE(u.""bHabilitado"", 1) = 1";

        var row = await _session.Connection.QueryFirstOrDefaultAsync<UsuarioDetalleDto>(
            sql,
            new { Id = idUsuario, TenantId = tenantId },
            _session.Transaction);

        if (row is null) return null;

        var depts = await ListarDepartamentosAsync(idUsuario, tenantId, cancellationToken);
        var roles = await ListarRolesAsync(idUsuario, tenantId, cancellationToken);

        return new UsuarioDetalleDto
        {
            IdUsuario = row.IdUsuario,
            TenantId = row.TenantId,
            Email = row.Email,
            NombreCompleto = row.NombreCompleto,
            Rut = row.Rut,
            Cargo = row.Cargo,
            Telefono = row.Telefono,
            Celular = row.Celular,
            FotoUrl = row.FotoUrl,
            IdiomaPreferido = row.IdiomaPreferido,
            ZonaHoraria = row.ZonaHoraria,
            EsSuperAdmin = row.EsSuperAdmin,
            EstadoUsuario = row.EstadoUsuario,
            DebeCambiarPassword = row.DebeCambiarPassword,
            Habilitado = row.Habilitado,
            UltimoAcceso = row.UltimoAcceso,
            Departamentos = depts.ToList(),
            Roles = roles.ToList()
        };
    }

    public async Task<bool> ExisteEmailOtroAsync(long? tenantId, string email, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Usuario"" u
                WHERE u.""TenantId"" = @TenantId
                  AND COALESCE(u.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(u.""Email"")) = LOWER(TRIM(@Email))
                  AND (@ExcluirId IS NULL OR u.""Id"" <> @ExcluirId)
            )";

        return await _session.Connection.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Email = email, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> ExisteRutOtroAsync(long? tenantId, string? rut, long? excluirId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rut)) return false;

        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Usuario"" u
                WHERE u.""TenantId"" = @TenantId
                  AND COALESCE(u.""bHabilitado"", 1) = 1
                  AND TRIM(u.""Rut"") = TRIM(@Rut)
                  AND (@ExcluirId IS NULL OR u.""Id"" <> @ExcluirId)
            )";

        return await _session.Connection.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Rut = rut, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<long> InsertarAsync(UsuarioInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""Usuario"" (
                ""TenantId"", ""Email"", ""NombreCompleto"", ""Rut"", ""Cargo"",
                ""Telefono"", ""Celular"", ""FotoUrl"", ""IdiomaPreferido"",
                ""ZonaHoraria"", ""PasswordHash"", ""EstadoUsuario"",
                ""bDebeCambiarPassword"", ""bEsSuperAdmin"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Email, @NombreCompleto, @Rut, @Cargo,
                @Telefono, @Celular, @FotoUrl, @IdiomaPreferido,
                @ZonaHoraria, @PasswordHash, @EstadoUsuario,
                @DebeCambiarPassword, @EsSuperAdmin, 1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        return await _session.Connection.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(UsuarioUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Usuario""
            SET ""Email"" = @Email,
                ""NombreCompleto"" = @NombreCompleto,
                ""Rut"" = @Rut,
                ""Cargo"" = @Cargo,
                ""Telefono"" = @Telefono,
                ""Celular"" = @Celular,
                ""IdiomaPreferido"" = @IdiomaPreferido,
                ""ZonaHoraria"" = @ZonaHoraria,
                ""EstadoUsuario"" = @EstadoUsuario,
                ""bDebeCambiarPassword"" = @DebeCambiarPassword,
                ""bEsSuperAdmin"" = @EsSuperAdmin,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND (""TenantId"" = @TenantId OR (""bEsSuperAdmin"" = 1 AND ""TenantId"" IS NULL))
              AND COALESCE(""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long idUsuario, long? tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Usuario""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""Id"" = @Id
              AND (""TenantId"" = @TenantId OR (""bEsSuperAdmin"" = 1 AND ""TenantId"" IS NULL))
              AND COALESCE(""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(
            sql,
            new { Id = idUsuario, TenantId = tenantId, Usuario = usuarioModificacion },
            _session.Transaction);
    }

    public async Task<int> ActualizarPasswordAsync(long idUsuario, string passwordHash, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Usuario""
            SET ""PasswordHash"" = @PasswordHash,
                ""bDebeCambiarPassword"" = 0,
                ""PasswordCambiadoEn"" = NOW(),
                ""IntentosFallidos"" = 0,
                ""BloqueadoHasta"" = NULL,
                ""FechaModificacion"" = NOW()
            WHERE ""Id"" = @Id
              AND COALESCE(""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(
            sql,
            new { Id = idUsuario, PasswordHash = passwordHash },
            _session.Transaction);
    }

    public async Task<int> ReemplazarDepartamentosAsync(long idUsuario, long tenantId, IEnumerable<UsuarioDepartamentoRow> filas, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sqlDeshabilitar = @"
            UPDATE public.""UsuarioDepartamento""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""UsuarioId"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        await _session.Connection.ExecuteAsync(
            sqlDeshabilitar,
            new { Id = idUsuario, TenantId = tenantId, Usuario = usuarioAccion },
            _session.Transaction);

        const string sqlInsertar = @"
            INSERT INTO public.""UsuarioDepartamento"" (
                ""TenantId"", ""UsuarioId"", ""DepartamentoId"", ""bEsPrincipal"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @UsuarioId, @DepartamentoId, @EsPrincipal, 1, @UsuarioCreacion
            )";

        var insertados = 0;
        foreach (var f in filas)
        {
            insertados += await _session.Connection.ExecuteAsync(
                sqlInsertar,
                new
                {
                    TenantId = tenantId,
                    UsuarioId = idUsuario,
                    f.DepartamentoId,
                    EsPrincipal = f.EsPrincipal,
                    UsuarioCreacion = usuarioAccion
                },
                _session.Transaction);
        }

        return insertados;
    }

    public async Task<int> ReemplazarRolesAsync(long idUsuario, long tenantId, IEnumerable<UsuarioRolRow> filas, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sqlDeshabilitar = @"
            UPDATE public.""UsuarioRol""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""UsuarioId"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        await _session.Connection.ExecuteAsync(
            sqlDeshabilitar,
            new { Id = idUsuario, TenantId = tenantId, Usuario = usuarioAccion },
            _session.Transaction);

        const string sqlInsertar = @"
            INSERT INTO public.""UsuarioRol"" (
                ""TenantId"", ""UsuarioId"", ""RolId"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @UsuarioId, @RolId, 1, @UsuarioCreacion
            )";

        var insertados = 0;
        foreach (var f in filas)
        {
            insertados += await _session.Connection.ExecuteAsync(
                sqlInsertar,
                new
                {
                    TenantId = tenantId,
                    UsuarioId = idUsuario,
                    f.RolId,
                    UsuarioCreacion = usuarioAccion
                },
                _session.Transaction);
        }

        return insertados;
    }

    public async Task<IReadOnlyList<UsuarioDepartamentoItemDto>> ListarDepartamentosAsync(long idUsuario, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                d.""Id"" AS IdDepartamento,
                d.""Nombre"",
                COALESCE(ud.""bEsPrincipal"", 0) AS EsPrincipal
            FROM public.""UsuarioDepartamento"" ud
            INNER JOIN public.""Departamento"" d
                ON d.""Id"" = ud.""DepartamentoId""
               AND COALESCE(d.""bHabilitado"", 1) = 1
            WHERE ud.""UsuarioId"" = @Id
              AND ud.""TenantId"" = @TenantId
              AND COALESCE(ud.""bHabilitado"", 1) = 1
            ORDER BY COALESCE(ud.""bEsPrincipal"", 0) DESC, d.""Nombre"" ASC";

        var rows = await _session.Connection.QueryAsync<UsuarioDepartamentoItemDto>(
            sql,
            new { Id = idUsuario, TenantId = tenantId },
            _session.Transaction);
        return rows.ToList();
    }

    public async Task<IReadOnlyList<UsuarioRolItemDto>> ListarRolesAsync(long idUsuario, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                r.""Id"" AS IdRol,
                r.""Nombre""
            FROM public.""UsuarioRol"" ur
            INNER JOIN public.""Rol"" r
                ON r.""Id"" = ur.""RolId""
               AND COALESCE(r.""bHabilitado"", 1) = 1
            WHERE ur.""UsuarioId"" = @Id
              AND ur.""TenantId"" = @TenantId
              AND COALESCE(ur.""bHabilitado"", 1) = 1
            ORDER BY r.""Nombre"" ASC";

        var rows = await _session.Connection.QueryAsync<UsuarioRolItemDto>(
            sql,
            new { Id = idUsuario, TenantId = tenantId },
            _session.Transaction);
        return rows.ToList();
    }

    public async Task<int> CambiarEstadoAsync(long idUsuario, long tenantId, string estadoNuevo, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Usuario""
            SET ""EstadoUsuario"" = @EstadoNuevo,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""Id"" = @Id
              AND (""TenantId"" = @TenantId OR (""bEsSuperAdmin"" = 1 AND ""TenantId"" IS NULL))
              AND COALESCE(""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(
            sql,
            new { Id = idUsuario, TenantId = tenantId, EstadoNuevo = estadoNuevo, Usuario = usuarioAccion },
            _session.Transaction);
    }

    public async Task<int> ReiniciarIntentosAsync(long idUsuario, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Usuario""
            SET ""IntentosFallidos"" = 0,
                ""BloqueadoHasta"" = NULL,
                ""EstadoUsuario"" = 'Activo',
                ""FechaModificacion"" = NOW()
            WHERE ""Id"" = @Id
              AND COALESCE(""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(
            sql,
            new { Id = idUsuario },
            _session.Transaction);
    }
}
