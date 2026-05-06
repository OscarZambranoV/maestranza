using System.Data;
using Dapper;
using Maestranza.Compartido.Repositorios;
using Maestranza.Compartido.Tenant;
using Maestranza.DAL.Infraestructura;
using Npgsql;

namespace Maestranza.DAL.Repositorios;

public sealed class TenantAltaRepositorio : ITenantAltaRepositorio
{
    private readonly IDbSession _session;
    private bool? _suscripcionTieneLimiteUsuarios;

    public TenantAltaRepositorio(IDbSession session)
    {
        _session = session;
    }

    private async Task<bool> SuscripcionTieneColumnaLimiteUsuariosAsync()
    {
        if (_suscripcionTieneLimiteUsuarios.HasValue)
        {
            return _suscripcionTieneLimiteUsuarios.Value;
        }

        _suscripcionTieneLimiteUsuarios = await PgTieneColumnaEnRelacion.RelacionTieneColumnaAsync(
                _session.Connection,
                _session.Transaction,
                "SuscripcionTenant",
                "LimiteUsuarios")
            .ConfigureAwait(false);

        return _suscripcionTieneLimiteUsuarios.Value;
    }

    public async Task<TenantAltaOperacionResultado> CrearTenantConAdministradorAsync(
        TenantAltaSolicitud solicitud,
        string passwordHash,
        string slugFinal,
        long actorUsuarioId,
        decimal montoMensualSuscripcion,
        int? limiteUsuariosSuscripcion)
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

            var tr = _session.Transaction!;
            long? plantillaTenantId = await cn.QuerySingleOrDefaultAsync<long?>(
                @"
                    SELECT t.""Id""
                    FROM public.""Tenant"" t
                    WHERE COALESCE(t.""bHabilitado"", 1) = 1
                      AND EXISTS (
                          SELECT 1
                          FROM public.""Rol"" r
                          WHERE r.""TenantId"" = t.""Id""
                            AND COALESCE(r.""bHabilitado"", 1) = 1
                      )
                    ORDER BY t.""Id"" ASC
                    LIMIT 1",
                transaction: tr);

            const string insertTenant = @"
                INSERT INTO public.""Tenant"" (
                    ""RazonSocial"", ""NombreFantasia"", ""Rut"", ""DigitoVerificador"", ""Giro"",
                    ""Slug"", ""EmailContacto"", ""Telefono"", ""IdiomaDefault"", ""ZonaHorariaDefault"",
                    ""FechaActivacion"", ""bHabilitado"", ""UsuarioCreacion""
                )
                VALUES (
                    @RazonSocial,
                    @NombreFantasia,
                    @Rut,
                    @DigitoVerificador,
                    NULL,
                    @Slug,
                    @EmailContacto,
                    @Telefono,
                    'es-CL',
                    'America/Santiago',
                    NOW(),
                    1,
                    @UsuarioCreacion
                )
                RETURNING ""Id""";

            long idTenant = await cn.ExecuteScalarAsync<long>(
                insertTenant,
                new
                {
                    RazonSocial = solicitud.RazonSocial,
                    NombreFantasia = solicitud.NombreFantasia,
                    Rut = solicitud.Rut,
                    DigitoVerificador = solicitud.DigitoVerificador,
                    Slug = slugFinal,
                    EmailContacto = solicitud.EmailContacto,
                    Telefono = solicitud.Telefono,
                    UsuarioCreacion = actorUsuarioId
                },
                tr);

            var planNombre = string.IsNullOrWhiteSpace(solicitud.PlanNombre)
                ? "Standard"
                : solicitud.PlanNombre.Trim();
            if (planNombre.Length > 60)
            {
                planNombre = planNombre[..60];
            }

            var tieneLimCol = await SuscripcionTieneColumnaLimiteUsuariosAsync().ConfigureAwait(false);

            if (tieneLimCol)
            {
                const string insertSubLim = @"
                    INSERT INTO public.""SuscripcionTenant"" (
                        ""TenantId"", ""Plan"", ""MontoMensual"", ""Moneda"", ""Estado"",
                        ""DiaCobro"", ""LimiteUsuarios"", ""bHabilitado"", ""UsuarioCreacion""
                    )
                    VALUES (
                        @TenantId,
                        @Plan,
                        @MontoMensual,
                        'CLP',
                        'Activa',
                        1,
                        @LimiteUsuarios,
                        1,
                        @UsuarioCreacion
                    )";

                await cn.ExecuteAsync(
                        insertSubLim,
                        new
                        {
                            TenantId = idTenant,
                            Plan = planNombre,
                            MontoMensual = montoMensualSuscripcion,
                            LimiteUsuarios = limiteUsuariosSuscripcion,
                            UsuarioCreacion = actorUsuarioId,
                        },
                        tr)
                    .ConfigureAwait(false);
            }
            else
            {
                const string insertSub = @"
                    INSERT INTO public.""SuscripcionTenant"" (
                        ""TenantId"", ""Plan"", ""MontoMensual"", ""Moneda"", ""Estado"",
                        ""DiaCobro"", ""bHabilitado"", ""UsuarioCreacion""
                    )
                    VALUES (
                        @TenantId,
                        @Plan,
                        @MontoMensual,
                        'CLP',
                        'Activa',
                        1,
                        1,
                        @UsuarioCreacion
                    )";

                await cn.ExecuteAsync(
                        insertSub,
                        new
                        {
                            TenantId = idTenant,
                            Plan = planNombre,
                            MontoMensual = montoMensualSuscripcion,
                            UsuarioCreacion = actorUsuarioId,
                        },
                        tr)
                    .ConfigureAwait(false);
            }

            long idRolAdministrador;

            if (plantillaTenantId.HasValue)
            {
                idRolAdministrador = await ClonarRolesYPermisosAsync(
                    cn,
                    tr,
                    plantillaTenantId.Value,
                    idTenant,
                    actorUsuarioId);
            }
            else
            {
                idRolAdministrador = await CrearSoloRolAdministradorAsync(cn, tr, idTenant, actorUsuarioId);
                await OtorgarTodosLosPermisosAlRolAsync(cn, tr, idTenant, idRolAdministrador, actorUsuarioId);
            }

            var nombreCompletoAdmin = ConcatenarNombre(solicitud.AdminNombre, solicitud.AdminApellido);

            const string insertUsuario = @"
                INSERT INTO public.""Usuario"" (
                    ""TenantId"", ""Email"", ""NombreCompleto"", ""Rut"", ""Cargo"", ""Telefono"",
                    ""PasswordHash"", ""bDebeCambiarPassword"", ""IntentosFallidos"",
                    ""bEsSuperAdmin"", ""EstadoUsuario"", ""bHabilitado"",
                    ""UsuarioCreacion""
                )
                VALUES (
                    @TenantId, @Email, @NombreCompleto, @AdminRut, 'AdminTenant', @AdminTelefono,
                    @PasswordHash, 1, 0,
                    0, 'Activo', 1,
                    @UsuarioCreacion
                )
                RETURNING ""Id""";

            var adminTel = string.IsNullOrWhiteSpace(solicitud.AdminTelefono) ? null : solicitud.AdminTelefono.Trim();
            var rutAdmin = RutUsuarioInsercion(solicitud.AdminRut);

            long idUsuarioAdmin = await cn.ExecuteScalarAsync<long>(
                insertUsuario,
                new
                {
                    TenantId = idTenant,
                    Email = solicitud.AdminEmail.Trim(),
                    NombreCompleto = nombreCompletoAdmin,
                    AdminRut = rutAdmin,
                    AdminTelefono = adminTel,
                    PasswordHash = passwordHash,
                    UsuarioCreacion = actorUsuarioId
                },
                tr);

            const string insertUr = @"
                INSERT INTO public.""UsuarioRol"" (""TenantId"", ""UsuarioId"", ""RolId"", ""bHabilitado"", ""UsuarioCreacion"")
                VALUES (@TenantId, @UsuarioId, @RolId, 1, @UsuarioCreacion)";

            await cn.ExecuteAsync(insertUr,
                new
                {
                    TenantId = idTenant,
                    UsuarioId = idUsuarioAdmin,
                    RolId = idRolAdministrador,
                    UsuarioCreacion = actorUsuarioId
                }, tr);

            if (startedLocalTransaction)
            {
                _session.Commit();
            }

            return TenantAltaOperacionResultado.Ok(idTenant, slugFinal);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            if (startedLocalTransaction)
            {
                _session.Rollback();
            }

            var c = ex.ConstraintName ?? string.Empty;
            if (string.Equals(c, "UX_Tenant_Slug", StringComparison.OrdinalIgnoreCase))
            {
                return TenantAltaOperacionResultado.Fail("Ya existe una empresa con el mismo código (slug). Prueba otro código.");
            }

            if (string.Equals(c, "UX_Tenant_Rut", StringComparison.OrdinalIgnoreCase))
            {
                return TenantAltaOperacionResultado.Fail("Ya existe una empresa registrada con el mismo RUT.");
            }

            if (string.Equals(c, "UX_Usuario_Email_Tenant", StringComparison.OrdinalIgnoreCase)
                || string.Equals(c, "UX_Usuario_Email_Global", StringComparison.OrdinalIgnoreCase))
            {
                return TenantAltaOperacionResultado.Fail("Ya existe un usuario con ese email (en esta empresa o como usuario global).");
            }

            if (string.Equals(c, "UX_Usuario_Rut_Tenant", StringComparison.OrdinalIgnoreCase))
            {
                return TenantAltaOperacionResultado.Fail("Ya existe un usuario con ese RUT en la empresa.");
            }

            return TenantAltaOperacionResultado.Fail("No se pudo crear la empresa: conflicto de datos únicos.");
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

    private static string ConcatenarNombre(string nombre, string? apellido)
    {
        nombre = nombre.Trim();
        apellido = string.IsNullOrWhiteSpace(apellido) ? string.Empty : apellido.Trim();
        var full = $"{nombre} {apellido}".Trim();
        return full.Length <= 220 ? full : full[..220];
    }

    private static async Task<long> ClonarRolesYPermisosAsync(
        IDbConnection cn,
        IDbTransaction tr,
        long plantillaTenantId,
        long idTenant,
        long actorUsuarioId)
    {
        const string selectRoles = @"
            SELECT ""Id"", ""Nombre"", ""Codigo"", ""Descripcion"", ""bEsAdminTenant"", ""bEsRolSistema""
            FROM public.""Rol""
            WHERE ""TenantId"" = @TenantId AND COALESCE(""bHabilitado"", 1) = 1
            ORDER BY ""Id"" ASC";

        var roles = (await cn.QueryAsync<RolCopia>(
            selectRoles,
            new { TenantId = plantillaTenantId },
            tr)).ToList();

        if (roles.Count == 0)
        {
            var solo = await CrearSoloRolAdministradorAsync(cn, tr, idTenant, actorUsuarioId);
            await OtorgarTodosLosPermisosAlRolAsync(cn, tr, idTenant, solo, actorUsuarioId);
            return solo;
        }

        var map = new Dictionary<long, long>();

        const string insertRol = @"
                INSERT INTO public.""Rol"" (
                    ""TenantId"", ""Nombre"", ""Codigo"", ""Descripcion"",
                    ""bEsAdminTenant"", ""bEsRolSistema"", ""bHabilitado"",
                    ""UsuarioCreacion""
                )
                VALUES (
                    @TenantId, @Nombre, @Codigo, @Descripcion,
                    @bEsAdminTenant, @bEsRolSistema, 1,
                    @UsuarioCreacion
                )
                RETURNING ""Id""";

        foreach (var r in roles)
        {
            var nuevoId = await cn.ExecuteScalarAsync<long>(
                insertRol,
                new
                {
                    TenantId = idTenant,
                    r.Nombre,
                    r.Codigo,
                    Descripcion = r.Descripcion,
                    r.bEsAdminTenant,
                    r.bEsRolSistema,
                    UsuarioCreacion = actorUsuarioId
                },
                tr);
            map[r.Id] = nuevoId;
        }

        foreach (var r in roles)
        {
            await cn.ExecuteAsync(
                @"
                    INSERT INTO public.""RolPermiso"" (
                        ""TenantId"", ""RolId"", ""PermisoId"", ""Scope"", ""bHabilitado"", ""UsuarioCreacion""
                    )
                    SELECT @NewTenant, @NewRolId, ""PermisoId"", ""Scope"", 1, @Actor
                    FROM public.""RolPermiso""
                    WHERE ""TenantId"" = @TplTenant AND ""RolId"" = @OldRolId
                      AND COALESCE(""bHabilitado"", 1) = 1",
                new
                {
                    NewTenant = idTenant,
                    NewRolId = map[r.Id],
                    TplTenant = plantillaTenantId,
                    OldRolId = r.Id,
                    Actor = actorUsuarioId
                },
                tr);
        }

        var idAdmin = await cn.ExecuteScalarAsync<long?>(
            @"
                SELECT ""Id""
                FROM public.""Rol""
                WHERE ""TenantId"" = @TenantId AND ""bEsAdminTenant"" = 1 AND COALESCE(""bHabilitado"", 1) = 1
                ORDER BY ""Id"" ASC
                LIMIT 1",
            new { TenantId = idTenant },
            tr);

        if (idAdmin.HasValue)
        {
            return idAdmin.Value;
        }

        if (roles.Count != 0 && map.TryGetValue(roles.First().Id, out var fallback))
        {
            return fallback;
        }

        if (map.Count == 0)
        {
            var soloFallback = await CrearSoloRolAdministradorAsync(cn, tr, idTenant, actorUsuarioId);
            await OtorgarTodosLosPermisosAlRolAsync(cn, tr, idTenant, soloFallback, actorUsuarioId);
            return soloFallback;
        }

        return map.Values.First();
    }

    private static async Task<long> CrearSoloRolAdministradorAsync(IDbConnection cn, IDbTransaction tr, long idTenant, long actorUsuarioId)
    {
        const string sql = @"
                INSERT INTO public.""Rol"" (
                    ""TenantId"", ""Nombre"", ""Codigo"", ""Descripcion"",
                    ""bEsAdminTenant"", ""bEsRolSistema"", ""bHabilitado"",
                    ""UsuarioCreacion""
                )
                VALUES (
                    @TenantId, 'Administrador empresa', 'ADMIN_TENANT',
                    'Rol inicial con gestión amplia del tenant.', 1, 1, 1, @UsuarioCreacion
                )
                RETURNING ""Id""";

        return await cn.ExecuteScalarAsync<long>(
            sql,
            new { TenantId = idTenant, UsuarioCreacion = actorUsuarioId },
            tr);
    }

    private static string? RutUsuarioInsercion(string? rut)
    {
        if (string.IsNullOrWhiteSpace(rut))
        {
            return null;
        }

        var t = rut.Trim().Replace(".", string.Empty).Replace("-", string.Empty);
        return t.Length <= 20 ? t : t[..20];
    }

    private static async Task OtorgarTodosLosPermisosAlRolAsync(
        IDbConnection cn,
        IDbTransaction tr,
        long tenantId,
        long rolId,
        long actorUsuarioId)
    {
        await cn.ExecuteAsync(
            @"
                INSERT INTO public.""RolPermiso"" (""TenantId"", ""RolId"", ""PermisoId"", ""Scope"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, @RolId, p.""Id"", 'tenant', 1, @Actor
                FROM public.""Permiso"" p
                WHERE COALESCE(p.""bHabilitado"", 1) = 1
                  AND NOT EXISTS (
                      SELECT 1 FROM public.""RolPermiso"" rp
                      WHERE rp.""TenantId"" = @TenantId AND rp.""RolId"" = @RolId
                        AND rp.""PermisoId"" = p.""Id"" AND rp.""Scope"" = 'tenant'
                        AND COALESCE(rp.""bHabilitado"", 1) = 1
                  )",
            new { TenantId = tenantId, RolId = rolId, Actor = actorUsuarioId },
            tr);
    }

    private sealed record RolCopia(long Id, string Nombre, string Codigo, string? Descripcion, short bEsAdminTenant, short bEsRolSistema);
}
