using System.Data;
using Dapper;
using Maestranza.Compartido.Autenticacion;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;
using Npgsql;

namespace Maestranza.DAL.Repositorios;

public sealed class PasswordRecoveryRepositorio : IPasswordRecoveryRepositorio
{
    private readonly IDbSession _session;

    public PasswordRecoveryRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<PasswordRecoveryTokenDto?> BuscarUsuarioParaRecuperacionAsync(string email)
    {
        const string sql = @"
            SELECT
                u.""Id""::int AS IdUsuario,
                u.""Email"" AS Email,
                CASE
                    WHEN u.""EstadoUsuario"" = 'Activo' AND COALESCE(u.""bHabilitado"", 1) = 1 THEN 1
                    ELSE 0
                END AS ActivoUsuario,
                CASE
                    WHEN COALESCE(u.""bEsSuperAdmin"", 0) = 1 THEN 1
                    WHEN EXISTS (
                        SELECT 1
                        FROM public.""UsuarioRol"" ur
                        INNER JOIN public.""Tenant"" t ON t.""Id"" = ur.""TenantId""
                        WHERE ur.""UsuarioId"" = u.""Id""
                          AND COALESCE(ur.""bHabilitado"", 1) = 1
                          AND COALESCE(t.""bHabilitado"", 1) = 1
                    ) THEN 1
                    ELSE 0
                END AS TieneEmpresasActivos,
                0 AS IdPasswordRecoveryToken
            FROM public.""Usuario"" u
            WHERE LOWER(TRIM(u.""Email"")) = LOWER(TRIM(@Email))
            LIMIT 1";

        return await _session.Connection.QueryFirstOrDefaultAsync<PasswordRecoveryTokenDto>(
            sql,
            new { Email = email },
            _session.Transaction);
    }

    public async Task<int> CrearTokenRecuperacionAsync(int idUsuario, string tokenHash, DateTime fechaExpiracion, string? ipAddress, string? userAgent)
    {
        const string sql = @"
            INSERT INTO public.password_recovery_token
                (id_usuario, token_hash, fecha_expiracion, usado, activo, ip_solicitud, user_agent_solicitud)
            VALUES
                (@IdUsuario, @TokenHash, @FechaExpiracion, 0, 1, @IpAddress, @UserAgent)
            RETURNING id_password_recovery_token";

        try
        {
            return await _session.Connection.ExecuteScalarAsync<int>(sql, new
            {
                IdUsuario = idUsuario,
                TokenHash = tokenHash,
                FechaExpiracion = fechaExpiracion,
                IpAddress = ipAddress,
                UserAgent = userAgent
            }, _session.Transaction);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return 0;
        }
    }

    public Task InvalidarTokensPendientesAsync(int idUsuario)
    {
        const string sql = @"
            UPDATE public.password_recovery_token
            SET activo = 0,
                fecha_modificacion = NOW()
            WHERE id_usuario = @IdUsuario
              AND COALESCE(activo, 1) = 1
              AND COALESCE(usado, 0) = 0";

        return TryExecuteAsync(() => _session.Connection.ExecuteAsync(sql, new { IdUsuario = idUsuario }, _session.Transaction));
    }

    public async Task<PasswordRecoveryTokenValidationDto?> ObtenerTokenValidoAsync(string tokenHash)
    {
        const string sql = @"
            SELECT
                prt.id_password_recovery_token AS IdPasswordRecoveryToken,
                prt.id_usuario AS IdUsuario,
                u.""Email"" AS Email,
                prt.fecha_expiracion AS FechaExpiracion,
                COALESCE(prt.usado, 0) AS Usado,
                CASE
                    WHEN u.""EstadoUsuario"" = 'Activo' AND COALESCE(u.""bHabilitado"", 1) = 1 THEN 1
                    ELSE 0
                END AS ActivoUsuario
            FROM public.password_recovery_token prt
            INNER JOIN public.""Usuario"" u ON u.""Id"" = prt.id_usuario
            WHERE prt.token_hash = @TokenHash
              AND COALESCE(prt.activo, 1) = 1
            LIMIT 1";

        try
        {
            return await _session.Connection.QueryFirstOrDefaultAsync<PasswordRecoveryTokenValidationDto>(
                sql,
                new { TokenHash = tokenHash },
                _session.Transaction);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return null;
        }
    }

    public async Task<int> RestablecerPasswordAsync(int idUsuario, string passwordHash, int idPasswordRecoveryToken, string? ipAddress, string? userAgent)
    {
        var cn = _session.Connection;
        var startedLocalTransaction = false;

        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                startedLocalTransaction = true;
            }

            var tr = _session.Transaction;

            const string updatePasswordSql = @"
                UPDATE public.""Usuario""
                SET ""PasswordHash"" = @PasswordHash,
                    ""bDebeCambiarPassword"" = 1,
                    ""PasswordCambiadoEn"" = NOW(),
                    ""FechaModificacion"" = NOW(),
                    ""UsuarioModificacion"" = @IdUsuario
                WHERE ""Id"" = @IdUsuario
                  AND ""EstadoUsuario"" = 'Activo'
                  AND COALESCE(""bHabilitado"", 1) = 1";

            var rows = await cn.ExecuteAsync(updatePasswordSql, new
            {
                IdUsuario = idUsuario,
                PasswordHash = passwordHash
            }, tr);

            if (rows <= 0)
            {
                if (startedLocalTransaction)
                {
                    _session.Rollback();
                }

                return 0;
            }

            try
            {
                const string markUsedSql = @"
                    UPDATE public.password_recovery_token
                    SET usado = 1,
                        activo = 0,
                        fecha_uso = NOW(),
                        ip_uso = @IpAddress,
                        user_agent_uso = @UserAgent,
                        fecha_modificacion = NOW()
                    WHERE id_password_recovery_token = @IdPasswordRecoveryToken";

                await cn.ExecuteAsync(markUsedSql, new
                {
                    IdPasswordRecoveryToken = idPasswordRecoveryToken,
                    IpAddress = ipAddress,
                    UserAgent = userAgent
                }, tr);

                await InvalidarTokensPendientesExecAsync(idUsuario, tr).ConfigureAwait(false);

                const string closeSessionsSql = @"
                    UPDATE public.sesion
                    SET activo = 0
                    WHERE id_usuario = @IdUsuario
                      AND COALESCE(activo, 1) = 1";

                await cn.ExecuteAsync(closeSessionsSql, new { IdUsuario = idUsuario }, tr);
            }
            catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
            {
            }

            if (startedLocalTransaction)
            {
                _session.Commit();
            }

            return rows;
        }
        catch
        {
            if (startedLocalTransaction)
            {
                _session.Rollback();
            }

            throw;
        }
    }

    private Task InvalidarTokensPendientesExecAsync(int idUsuario, IDbTransaction? tr)
    {
        const string sql = @"
            UPDATE public.password_recovery_token
            SET activo = 0,
                fecha_modificacion = NOW()
            WHERE id_usuario = @IdUsuario
              AND COALESCE(activo, 1) = 1
              AND COALESCE(usado, 0) = 0";

        return _session.Connection.ExecuteAsync(sql, new { IdUsuario = idUsuario }, tr);
    }

    private static async Task TryExecuteAsync(Func<Task<int>> action)
    {
        try
        {
            await action().ConfigureAwait(false);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
    }
}
