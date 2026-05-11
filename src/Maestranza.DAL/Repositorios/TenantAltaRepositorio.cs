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
    private bool? _suscripcionTienePlanSuscripcionId;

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

    private async Task<bool> SuscripcionTieneColumnaPlanSuscripcionIdAsync()
    {
        if (_suscripcionTienePlanSuscripcionId.HasValue)
        {
            return _suscripcionTienePlanSuscripcionId.Value;
        }

        _suscripcionTienePlanSuscripcionId = await PgTieneColumnaEnRelacion.RelacionTieneColumnaAsync(
                _session.Connection,
                _session.Transaction,
                "SuscripcionTenant",
                "PlanSuscripcionId")
            .ConfigureAwait(false);

        return _suscripcionTienePlanSuscripcionId.Value;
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
            var tienePlanIdCol = await SuscripcionTieneColumnaPlanSuscripcionIdAsync().ConfigureAwait(false);
            var planSuscripcionId = tienePlanIdCol
                ? await ObtenerPlanSuscripcionIdAsync(cn, tr, planNombre).ConfigureAwait(false)
                : null;

            if (tieneLimCol)
            {
                var insertSubLim = tienePlanIdCol
                    ? @"
                    INSERT INTO public.""SuscripcionTenant"" (
                        ""TenantId"", ""PlanSuscripcionId"", ""Plan"", ""MontoMensual"", ""Moneda"", ""Estado"",
                        ""DiaCobro"", ""LimiteUsuarios"", ""bHabilitado"", ""UsuarioCreacion""
                    )
                    VALUES (
                        @TenantId,
                        @PlanSuscripcionId,
                        @Plan,
                        @MontoMensual,
                        'CLP',
                        'Activa',
                        1,
                        @LimiteUsuarios,
                        1,
                        @UsuarioCreacion
                    )"
                    : @"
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
                            PlanSuscripcionId = planSuscripcionId,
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
                var insertSub = tienePlanIdCol
                    ? @"
                    INSERT INTO public.""SuscripcionTenant"" (
                        ""TenantId"", ""PlanSuscripcionId"", ""Plan"", ""MontoMensual"", ""Moneda"", ""Estado"",
                        ""DiaCobro"", ""bHabilitado"", ""UsuarioCreacion""
                    )
                    VALUES (
                        @TenantId,
                        @PlanSuscripcionId,
                        @Plan,
                        @MontoMensual,
                        'CLP',
                        'Activa',
                        1,
                        1,
                        @UsuarioCreacion
                    )"
                    : @"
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
                            PlanSuscripcionId = planSuscripcionId,
                            Plan = planNombre,
                            MontoMensual = montoMensualSuscripcion,
                            UsuarioCreacion = actorUsuarioId,
                        },
                        tr)
                    .ConfigureAwait(false);
            }

            long? idRolAdministrador = null;

            if (plantillaTenantId.HasValue)
            {
                idRolAdministrador = await ClonarRolesYPermisosAsync(
                    cn,
                    tr,
                    plantillaTenantId.Value,
                    idTenant,
                    actorUsuarioId);
            }

            await SembrarPermisosGlobalesBaseAsync(cn, tr, actorUsuarioId).ConfigureAwait(false);
            await SembrarRolesBaseTenantAsync(cn, tr, idTenant, actorUsuarioId).ConfigureAwait(false);
            await SembrarCatalogosBaseTenantAsync(cn, tr, idTenant, actorUsuarioId).ConfigureAwait(false);
            await SembrarRolPermisoBaseAsync(cn, tr, idTenant, actorUsuarioId).ConfigureAwait(false);

            idRolAdministrador = await ObtenerRolAdministradorTenantAsync(cn, tr, idTenant)
                .ConfigureAwait(false) ?? idRolAdministrador;

            if (!idRolAdministrador.HasValue)
            {
                throw new InvalidOperationException("No se pudo resolver el rol AdminTenant para el tenant creado.");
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
                    RolId = idRolAdministrador.Value,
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

    private static Task<long?> ObtenerPlanSuscripcionIdAsync(IDbConnection cn, IDbTransaction tr, string planNombre) =>
        cn.QuerySingleOrDefaultAsync<long?>(
            @"
                SELECT ""Id""
                FROM public.""PlanSuscripcion""
                WHERE lower(trim(""Plan"")) = lower(trim(@Plan))
                  AND COALESCE(""bHabilitado"", 1) = 1
                ORDER BY ""Id"" ASC
                LIMIT 1",
            new { Plan = planNombre },
            tr);

    private static Task<long?> ObtenerRolAdministradorTenantAsync(IDbConnection cn, IDbTransaction tr, long tenantId) =>
        cn.QuerySingleOrDefaultAsync<long?>(
            @"
                SELECT ""Id""
                FROM public.""Rol""
                WHERE ""TenantId"" = @TenantId
                  AND ""bEsAdminTenant"" = 1
                  AND COALESCE(""bHabilitado"", 1) = 1
                ORDER BY ""Id"" ASC
                LIMIT 1",
            new { TenantId = tenantId },
            tr);

    private static async Task SembrarPermisosGlobalesBaseAsync(IDbConnection cn, IDbTransaction tr, long actorUsuarioId)
    {
        await cn.ExecuteAsync(
            @"
                WITH permisos(""Codigo"", ""Recurso"", ""Accion"", ""Descripcion"") AS (
                    VALUES
                        ('usuario.view', 'usuario', 'view', 'Ver usuarios'),
                        ('usuario.create', 'usuario', 'create', 'Crear usuarios'),
                        ('usuario.edit', 'usuario', 'edit', 'Editar usuarios'),
                        ('usuario.delete', 'usuario', 'delete', 'Deshabilitar usuarios'),
                        ('departamento.view', 'departamento', 'view', 'Ver departamentos'),
                        ('departamento.create', 'departamento', 'create', 'Crear departamentos'),
                        ('departamento.edit', 'departamento', 'edit', 'Editar departamentos'),
                        ('departamento.delete', 'departamento', 'delete', 'Deshabilitar departamentos'),
                        ('rol.view', 'rol', 'view', 'Ver roles'),
                        ('rol.create', 'rol', 'create', 'Crear roles'),
                        ('rol.edit', 'rol', 'edit', 'Editar roles'),
                        ('rol.delete', 'rol', 'delete', 'Deshabilitar roles'),
                        ('permiso.view', 'permiso', 'view', 'Ver permisos'),
                        ('cliente.view', 'cliente', 'view', 'Ver clientes'),
                        ('cliente.create', 'cliente', 'create', 'Crear clientes'),
                        ('cliente.edit', 'cliente', 'edit', 'Editar clientes'),
                        ('cliente.delete', 'cliente', 'delete', 'Deshabilitar clientes'),
                        ('proveedor.view', 'proveedor', 'view', 'Ver proveedores'),
                        ('proveedor.create', 'proveedor', 'create', 'Crear proveedores'),
                        ('proveedor.edit', 'proveedor', 'edit', 'Editar proveedores'),
                        ('proveedor.delete', 'proveedor', 'delete', 'Deshabilitar proveedores'),
                        ('giro.view', 'giro', 'view', 'Ver giros'),
                        ('giro.create', 'giro', 'create', 'Crear giros'),
                        ('giro.edit', 'giro', 'edit', 'Editar giros'),
                        ('oportunidad.view', 'oportunidad', 'view', 'Ver oportunidades'),
                        ('oportunidad.create', 'oportunidad', 'create', 'Crear oportunidades'),
                        ('oportunidad.edit', 'oportunidad', 'edit', 'Editar oportunidades'),
                        ('oportunidad.approve', 'oportunidad', 'approve', 'Aprobar oportunidades'),
                        ('oportunidad.close', 'oportunidad', 'close', 'Cerrar oportunidades'),
                        ('cotizacion.view', 'cotizacion', 'view', 'Ver cotizaciones'),
                        ('cotizacion.create', 'cotizacion', 'create', 'Crear cotizaciones'),
                        ('cotizacion.edit', 'cotizacion', 'edit', 'Editar cotizaciones'),
                        ('cotizacion.approve', 'cotizacion', 'approve', 'Aprobar cotizaciones'),
                        ('proyecto.view', 'proyecto', 'view', 'Ver proyectos'),
                        ('proyecto.create', 'proyecto', 'create', 'Crear proyectos'),
                        ('proyecto.edit', 'proyecto', 'edit', 'Editar proyectos'),
                        ('proyecto.close', 'proyecto', 'close', 'Cerrar proyectos'),
                        ('tareaProyecto.view', 'tareaProyecto', 'view', 'Ver tareas de proyecto'),
                        ('tareaProyecto.create', 'tareaProyecto', 'create', 'Crear tareas de proyecto'),
                        ('tareaProyecto.edit', 'tareaProyecto', 'edit', 'Editar tareas de proyecto'),
                        ('ordenTrabajo.view', 'ordenTrabajo', 'view', 'Ver ordenes de trabajo'),
                        ('ordenTrabajo.create', 'ordenTrabajo', 'create', 'Crear ordenes de trabajo'),
                        ('ordenTrabajo.edit', 'ordenTrabajo', 'edit', 'Editar ordenes de trabajo'),
                        ('ordenTrabajo.assign', 'ordenTrabajo', 'assign', 'Asignar ordenes de trabajo'),
                        ('bitacoraProyecto.view', 'bitacoraProyecto', 'view', 'Ver bitacora de proyecto'),
                        ('bitacoraProyecto.create', 'bitacoraProyecto', 'create', 'Crear entradas de bitacora'),
                        ('bitacoraProyecto.edit', 'bitacoraProyecto', 'edit', 'Editar entradas de bitacora'),
                        ('changeOrder.view', 'changeOrder', 'view', 'Ver change orders'),
                        ('changeOrder.create', 'changeOrder', 'create', 'Crear change orders'),
                        ('changeOrder.approve', 'changeOrder', 'approve', 'Aprobar change orders'),
                        ('referenciaPresupuesto.view', 'referenciaPresupuesto', 'view', 'Ver referencias de presupuesto'),
                        ('referenciaPresupuesto.edit', 'referenciaPresupuesto', 'edit', 'Editar referencias de presupuesto'),
                        ('bodega.view', 'bodega', 'view', 'Ver bodegas'),
                        ('bodega.create', 'bodega', 'create', 'Crear bodegas'),
                        ('bodega.edit', 'bodega', 'edit', 'Editar bodegas'),
                        ('material.view', 'material', 'view', 'Ver materiales'),
                        ('material.create', 'material', 'create', 'Crear materiales'),
                        ('material.edit', 'material', 'edit', 'Editar materiales'),
                        ('categoriaMaterial.view', 'categoriaMaterial', 'view', 'Ver categorias de material'),
                        ('materialProveedor.view', 'materialProveedor', 'view', 'Ver materiales por proveedor'),
                        ('movimientoStock.view', 'movimientoStock', 'view', 'Ver movimientos de stock'),
                        ('movimientoStock.create', 'movimientoStock', 'create', 'Crear movimientos de stock'),
                        ('tomaInventario.view', 'tomaInventario', 'view', 'Ver tomas de inventario'),
                        ('tomaInventario.create', 'tomaInventario', 'create', 'Crear tomas de inventario'),
                        ('activo.view', 'activo', 'view', 'Ver activos'),
                        ('activo.create', 'activo', 'create', 'Crear activos'),
                        ('activo.edit', 'activo', 'edit', 'Editar activos'),
                        ('categoriaActivo.view', 'categoriaActivo', 'view', 'Ver categorias de activo'),
                        ('estadoActivo.view', 'estadoActivo', 'view', 'Ver estados de activo'),
                        ('mantenimientoLog.view', 'mantenimientoLog', 'view', 'Ver mantenimientos'),
                        ('mantenimientoLog.create', 'mantenimientoLog', 'create', 'Crear mantenimientos'),
                        ('horarioTurno.view', 'horarioTurno', 'view', 'Ver turnos'),
                        ('horarioTurno.create', 'horarioTurno', 'create', 'Crear turnos'),
                        ('machineBooking.view', 'machineBooking', 'view', 'Ver reservas de maquina'),
                        ('machineBooking.create', 'machineBooking', 'create', 'Crear reservas de maquina'),
                        ('machineUsage.view', 'machineUsage', 'view', 'Ver uso de maquina'),
                        ('machineUsage.create', 'machineUsage', 'create', 'Registrar uso de maquina'),
                        ('ordenCompra.view', 'ordenCompra', 'view', 'Ver ordenes de compra'),
                        ('ordenCompra.create', 'ordenCompra', 'create', 'Crear ordenes de compra'),
                        ('ordenCompra.edit', 'ordenCompra', 'edit', 'Editar ordenes de compra'),
                        ('ordenCompra.send', 'ordenCompra', 'send', 'Enviar ordenes de compra'),
                        ('recepcionOrdenCompra.view', 'recepcionOrdenCompra', 'view', 'Ver recepciones de compra'),
                        ('recepcionOrdenCompra.create', 'recepcionOrdenCompra', 'create', 'Crear recepciones de compra'),
                        ('valeBodega.view', 'valeBodega', 'view', 'Ver vales de bodega'),
                        ('valeBodega.create', 'valeBodega', 'create', 'Crear vales de bodega'),
                        ('valeBodega.dispatch', 'valeBodega', 'dispatch', 'Despachar vales de bodega'),
                        ('facturaSubcontrato.view', 'facturaSubcontrato', 'view', 'Ver facturas de subcontrato'),
                        ('facturaSubcontrato.approve', 'facturaSubcontrato', 'approve', 'Aprobar facturas de subcontrato'),
                        ('controlCalidad.view', 'controlCalidad', 'view', 'Ver control de calidad'),
                        ('controlCalidad.create', 'controlCalidad', 'create', 'Crear control de calidad'),
                        ('controlCalidad.approve', 'controlCalidad', 'approve', 'Liberar control de calidad'),
                        ('despacho.view', 'despacho', 'view', 'Ver despachos'),
                        ('despacho.create', 'despacho', 'create', 'Crear despachos'),
                        ('facturaCliente.view', 'facturaCliente', 'view', 'Ver facturas de cliente'),
                        ('facturaCliente.create', 'facturaCliente', 'create', 'Crear facturas de cliente'),
                        ('facturaCliente.pay', 'facturaCliente', 'pay', 'Registrar pagos de factura cliente'),
                        ('adjunto.view', 'adjunto', 'view', 'Ver adjuntos'),
                        ('adjunto.upload', 'adjunto', 'upload', 'Subir adjuntos'),
                        ('auditLog.view', 'auditLog', 'view', 'Ver auditoria')
                )
                INSERT INTO public.""Permiso"" (""Codigo"", ""Recurso"", ""Accion"", ""Descripcion"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT p.""Codigo"", p.""Recurso"", p.""Accion"", p.""Descripcion"", 1, @Actor
                FROM permisos p
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM public.""Permiso"" x
                    WHERE lower(trim(x.""Codigo"")) = lower(trim(p.""Codigo""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { Actor = actorUsuarioId },
            tr);
    }

    private static async Task SembrarRolesBaseTenantAsync(IDbConnection cn, IDbTransaction tr, long tenantId, long actorUsuarioId)
    {
        await cn.ExecuteAsync(
            @"
                WITH roles(""Nombre"", ""Codigo"", ""Descripcion"", ""bEsAdminTenant"") AS (
                    VALUES
                        ('AdminTenant', 'ADMIN_TENANT', 'Admin total de la empresa.', 1),
                        ('Comercial', 'COMERCIAL', 'Oportunidades, clientes y cotizaciones.', 0),
                        ('JefeTaller', 'JEFE_TALLER', 'Proyectos, tareas, ODT y maquinas.', 0),
                        ('Operario', 'OPERARIO', 'Trabajo asignado y uso operativo.', 0),
                        ('Comprador', 'COMPRADOR', 'Ordenes de compra y proveedores.', 0),
                        ('Bodeguero', 'BODEGUERO', 'Inventario, recepcion de OC y vales de bodega.', 0),
                        ('Contador', 'CONTADOR', 'Reportes financieros, facturas y pagos.', 0)
                )
                INSERT INTO public.""Rol"" (
                    ""TenantId"", ""Nombre"", ""Codigo"", ""Descripcion"",
                    ""bEsAdminTenant"", ""bEsRolSistema"", ""bHabilitado"", ""UsuarioCreacion""
                )
                SELECT @TenantId, r.""Nombre"", r.""Codigo"", r.""Descripcion"", r.""bEsAdminTenant"", 1, 1, @Actor
                FROM roles r
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM public.""Rol"" x
                    WHERE x.""TenantId"" = @TenantId
                      AND lower(trim(x.""Nombre"")) = lower(trim(r.""Nombre""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);
    }

    private static async Task SembrarCatalogosBaseTenantAsync(IDbConnection cn, IDbTransaction tr, long tenantId, long actorUsuarioId)
    {
        await cn.ExecuteAsync(
            @"
                WITH unidades(""Codigo"", ""Nombre"", ""Tipo"", ""Decimales"") AS (
                    VALUES
                        ('UN', 'Unidad', 'Cantidad', 0),
                        ('KG', 'Kilogramo', 'Peso', 2),
                        ('TON', 'Tonelada', 'Peso', 3),
                        ('M', 'Metro', 'Longitud', 2),
                        ('M2', 'Metro cuadrado', 'Area', 2),
                        ('M3', 'Metro cubico', 'Volumen', 3),
                        ('LT', 'Litro', 'Volumen', 2),
                        ('HR', 'Hora', 'Tiempo', 2),
                        ('DIA', 'Dia', 'Tiempo', 2),
                        ('GL', 'Global / Suma alzada', 'Cantidad', 0)
                )
                INSERT INTO public.""UnidadMedida"" (""TenantId"", ""Codigo"", ""Nombre"", ""Tipo"", ""Decimales"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, u.""Codigo"", u.""Nombre"", u.""Tipo"", u.""Decimales"", 1, @Actor
                FROM unidades u
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""UnidadMedida"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Codigo"")) = lower(trim(u.""Codigo""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await GiroSiiCatalogo.SembrarAsync(cn, tr, tenantId, actorUsuarioId).ConfigureAwait(false);

        if (await ExisteTablaPublicaAsync(cn, tr, "FormaPago").ConfigureAwait(false))
        {
            await cn.ExecuteAsync(
                @"
                WITH formas(""Codigo"", ""Nombre"", ""Descripcion"", ""Tipo"", ""DiasVencimiento"", ""PorcentajeAnticipo"", ""NumeroCuotas"", ""IntervaloDiasCuotas"", ""TextoPlantilla"", ""Orden"") AS (
                    VALUES
                        ('CONTADO', 'Contado', 'Pago total al contado.', 'Contado', 0, NULL::numeric, 1, NULL::integer, 'Pago contado.', 10),
                        ('CREDITO_30', 'Credito 30 dias', 'Pago a 30 dias desde emision.', 'Credito', 30, NULL::numeric, 1, NULL::integer, 'Pago a 30 dias.', 20),
                        ('ANTICIPO_50_SALDO_ENTREGA', '50% anticipo, saldo contra entrega', 'Anticipo de 50% y saldo al entregar.', 'Mixta', NULL::integer, 50::numeric, 2, NULL::integer, '50% anticipo y saldo contra entrega.', 30),
                        ('ANTICIPO_30_SALDO_ENTREGA', '30% anticipo, saldo contra entrega', 'Anticipo de 30% y saldo al entregar.', 'Mixta', NULL::integer, 30::numeric, 2, NULL::integer, '30% anticipo y saldo contra entrega.', 40),
                        ('OTRO', 'Otro', 'Condicion de pago definida manualmente.', 'Otro', NULL::integer, NULL::numeric, 1, NULL::integer, NULL::text, 999)
                )
                INSERT INTO public.""FormaPago"" (
                    ""TenantId"", ""Codigo"", ""Nombre"", ""Descripcion"", ""Tipo"", ""DiasVencimiento"",
                    ""PorcentajeAnticipo"", ""NumeroCuotas"", ""IntervaloDiasCuotas"", ""TextoPlantilla"",
                    ""Orden"", ""bEsFormaSistema"", ""bHabilitado"", ""UsuarioCreacion""
                )
                SELECT
                    @TenantId, f.""Codigo"", f.""Nombre"", f.""Descripcion"", f.""Tipo"", f.""DiasVencimiento"",
                    f.""PorcentajeAnticipo"", f.""NumeroCuotas"", f.""IntervaloDiasCuotas"", f.""TextoPlantilla"",
                    f.""Orden"", 1, 1, @Actor
                FROM formas f
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""FormaPago"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Codigo"")) = lower(trim(f.""Codigo""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
                new { TenantId = tenantId, Actor = actorUsuarioId },
                tr);
        }

        await cn.ExecuteAsync(
            @"
                WITH origenes(""Nombre"", ""Descripcion"") AS (
                    VALUES
                        ('Licitacion', 'Origen inicial del sistema.'),
                        ('Correo', 'Origen inicial del sistema.'),
                        ('Telefono', 'Origen inicial del sistema.'),
                        ('Web', 'Origen inicial del sistema.'),
                        ('Referido', 'Origen inicial del sistema.'),
                        ('Visita', 'Origen inicial del sistema.')
                )
                INSERT INTO public.""OrigenOportunidad"" (""TenantId"", ""Nombre"", ""Descripcion"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, o.""Nombre"", o.""Descripcion"", 1, @Actor
                FROM origenes o
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""OrigenOportunidad"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Nombre"")) = lower(trim(o.""Nombre""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await cn.ExecuteAsync(
            @"
                WITH motivos(""Nombre"", ""Tipo"", ""Descripcion"") AS (
                    VALUES
                        ('Adjudicada y firmada', 'CierreExitoso', 'Cierre exitoso inicial.'),
                        ('Cliente desistio', 'CierreFallido', 'Cierre fallido inicial.'),
                        ('Cliente eligio otra opcion', 'CierreFallido', 'Cierre fallido inicial.'),
                        ('Precio alto', 'CierreFallido', 'Cierre fallido inicial.'),
                        ('Plazo corto', 'CierreFallido', 'Cierre fallido inicial.'),
                        ('No calificamos', 'CierreFallido', 'Cierre fallido inicial.'),
                        ('Decision interna no avanzar', 'CierreFallido', 'Cierre fallido inicial.')
                )
                INSERT INTO public.""MotivoCierreOportunidad"" (""TenantId"", ""Nombre"", ""Tipo"", ""Descripcion"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, m.""Nombre"", m.""Tipo"", m.""Descripcion"", 1, @Actor
                FROM motivos m
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""MotivoCierreOportunidad"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Nombre"")) = lower(trim(m.""Nombre""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await cn.ExecuteAsync(
            @"
                WITH feriados(""Fecha"", ""Nombre"", ""Recurrente"") AS (
                    VALUES
                        (make_date(EXTRACT(YEAR FROM CURRENT_DATE)::int, 1, 1), 'Ano nuevo', 1),
                        (make_date(EXTRACT(YEAR FROM CURRENT_DATE)::int, 5, 1), 'Dia del trabajador', 1),
                        (make_date(EXTRACT(YEAR FROM CURRENT_DATE)::int, 9, 18), 'Fiestas Patrias', 1),
                        (make_date(EXTRACT(YEAR FROM CURRENT_DATE)::int, 9, 19), 'Glorias del Ejercito', 1),
                        (make_date(EXTRACT(YEAR FROM CURRENT_DATE)::int, 12, 25), 'Navidad', 1)
                )
                INSERT INTO public.""Feriado"" (""TenantId"", ""Fecha"", ""Nombre"", ""bEsRecurrenteAnual"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, f.""Fecha"", f.""Nombre"", f.""Recurrente"", 1, @Actor
                FROM feriados f
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""Feriado"" x
                    WHERE x.""TenantId"" = @TenantId AND x.""Fecha"" = f.""Fecha""
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await cn.ExecuteAsync(
            @"
                WITH categorias(""Codigo"", ""Nombre"") AS (
                    VALUES
                        ('MAESTRO-SOLDADOR', 'Maestro Soldador'),
                        ('SOLD-3G', 'Soldador 3G'),
                        ('SOLD-6G', 'Soldador 6G'),
                        ('TORNERO', 'Tornero'),
                        ('FRESADOR', 'Fresador'),
                        ('PAILERO', 'Pailero'),
                        ('ARMADOR', 'Armador'),
                        ('AYUDANTE', 'Ayudante'),
                        ('PINTOR', 'Pintor'),
                        ('NOCHERO', 'Nochero'),
                        ('AUX-ASEO', 'Auxiliar de Aseo')
                )
                INSERT INTO public.""CategoriaManoObra"" (""TenantId"", ""Nombre"", ""Codigo"", ""Descripcion"", ""ModoPago"", ""TarifaBase"", ""Moneda"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, c.""Nombre"", c.""Codigo"", 'Categoria base del sistema.', 'Hora', 0, 'CLP', 1, @Actor
                FROM categorias c
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""CategoriaManoObra"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Nombre"")) = lower(trim(c.""Nombre""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await SembrarCatalogosProyectoAsync(cn, tr, tenantId, actorUsuarioId).ConfigureAwait(false);
        await SembrarCatalogosInventarioActivosComprasAsync(cn, tr, tenantId, actorUsuarioId).ConfigureAwait(false);
    }

    private static async Task<bool> ExisteTablaPublicaAsync(IDbConnection cn, IDbTransaction tr, string nombreTabla)
    {
        const string sql = @"
            SELECT COUNT(*)::int
              FROM pg_catalog.pg_class c
             INNER JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
             WHERE n.nspname = 'public'
               AND c.relname = @NombreTabla
               AND c.relkind = 'r'";

        var count = await cn.ExecuteScalarAsync<int>(
                sql,
                new { NombreTabla = nombreTabla },
                tr)
            .ConfigureAwait(false);
        return count > 0;
    }

    private static async Task SembrarCatalogosProyectoAsync(IDbConnection cn, IDbTransaction tr, long tenantId, long actorUsuarioId)
    {
        await cn.ExecuteAsync(
            @"
                WITH estados(""Codigo"", ""Nombre"", ""Color"", ""Orden"", ""Final"") AS (
                    VALUES
                        ('BORRADOR', 'Borrador', '#6c757d', 1, 0),
                        ('ENFLUJOAPROBACION', 'En flujo de aprobacion', '#0d6efd', 2, 0),
                        ('APROBADA', 'Aprobada', '#198754', 3, 0),
                        ('RECHAZADA', 'Rechazada', '#dc3545', 4, 1)
                )
                INSERT INTO public.""EstadoOportunidad"" (
                    ""TenantId"", ""Codigo"", ""Nombre"", ""Orden"", ""bEsEstadoSistema"",
                    ""bEsEstadoFinal"", ""Color"", ""bHabilitado"", ""UsuarioCreacion""
                )
                SELECT @TenantId, e.""Codigo"", e.""Nombre"", e.""Orden"", 1, e.""Final"", e.""Color"", 1, @Actor
                FROM estados e
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""EstadoOportunidad"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Codigo"")) = lower(trim(e.""Codigo""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await cn.ExecuteAsync(
            @"
                WITH estados(""Codigo"", ""Nombre"", ""Orden"", ""Final"", ""Color"") AS (
                    VALUES
                        ('PLANIFICADO', 'Planificado', 1, 0, '#6c757d'),
                        ('EN_EJECUCION', 'En ejecucion', 2, 0, '#0d6efd'),
                        ('PAUSADO', 'Pausado', 3, 0, '#ffc107'),
                        ('EN_REVISION', 'En revision', 4, 0, '#fd7e14'),
                        ('CERRADO', 'Cerrado', 5, 1, '#198754'),
                        ('CANCELADO', 'Cancelado', 6, 1, '#dc3545')
                )
                INSERT INTO public.""EstadoProyecto"" (""TenantId"", ""Codigo"", ""Nombre"", ""Orden"", ""bEsEstadoSistema"", ""bEsEstadoFinal"", ""Color"", ""Descripcion"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, e.""Codigo"", e.""Nombre"", e.""Orden"", 1, e.""Final"", e.""Color"", 'Estado base del sistema.', 1, @Actor
                FROM estados e
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""EstadoProyecto"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Codigo"")) = lower(trim(e.""Codigo""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await cn.ExecuteAsync(
            @"
                WITH estados(""Codigo"", ""Nombre"", ""Orden"", ""Final"", ""Color"") AS (
                    VALUES
                        ('PENDIENTE', 'Pendiente', 1, 0, '#6c757d'),
                        ('EN_CURSO', 'En curso', 2, 0, '#0d6efd'),
                        ('PAUSADA', 'Pausada', 3, 0, '#ffc107'),
                        ('EN_REVISION', 'En revision', 4, 0, '#fd7e14'),
                        ('COMPLETADA', 'Completada', 5, 1, '#198754'),
                        ('CANCELADA', 'Cancelada', 6, 1, '#dc3545')
                )
                INSERT INTO public.""EstadoOrdenTrabajo"" (""TenantId"", ""Codigo"", ""Nombre"", ""Orden"", ""bEsEstadoSistema"", ""bEsEstadoFinal"", ""Color"", ""Descripcion"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, e.""Codigo"", e.""Nombre"", e.""Orden"", 1, e.""Final"", e.""Color"", 'Estado base del sistema.', 1, @Actor
                FROM estados e
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""EstadoOrdenTrabajo"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Codigo"")) = lower(trim(e.""Codigo""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await cn.ExecuteAsync(
            @"
                WITH tipos(""Codigo"", ""Nombre"", ""Descripcion"") AS (
                    VALUES
                        ('INFORME_DIARIO', 'Informe diario', 'Resumen diario de avance.'),
                        ('AVANCE', 'Avance puntual', 'Avance puntual del proyecto.'),
                        ('INCIDENTE', 'Incidente', 'Incidente operativo.'),
                        ('NOTA_INTERNA', 'Nota interna', 'Nota interna del equipo.'),
                        ('COMUNICACION_CLIENTE', 'Comunicacion con el cliente', 'Comunicacion relevante con cliente.'),
                        ('HITO', 'Hito alcanzado', 'Hito alcanzado.'),
                        ('CORRECCION', 'Correccion de entrada anterior', 'Correccion de bitacora.')
                )
                INSERT INTO public.""TipoEntradaBitacora"" (""TenantId"", ""Codigo"", ""Nombre"", ""bEsTipoSistema"", ""Descripcion"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, t.""Codigo"", t.""Nombre"", 1, t.""Descripcion"", 1, @Actor
                FROM tipos t
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""TipoEntradaBitacora"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Codigo"")) = lower(trim(t.""Codigo""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);
    }

    private static async Task SembrarCatalogosInventarioActivosComprasAsync(IDbConnection cn, IDbTransaction tr, long tenantId, long actorUsuarioId)
    {
        await cn.ExecuteAsync(
            @"
                INSERT INTO public.""Bodega"" (""TenantId"", ""Codigo"", ""Nombre"", ""Descripcion"", ""TipoBodega"", ""bEsBodegaSistema"", ""bPermiteSalidaDirectaSinVale"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, 'BOD-CENTRAL', 'Bodega Central', 'Bodega central creada al provisionar tenant.', 'Central', 1, 0, 1, @Actor
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""Bodega"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Codigo"")) = 'bod-central'
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await cn.ExecuteAsync(
            @"
                WITH categorias(""Codigo"", ""Nombre"", ""Vida"") AS (
                    VALUES
                        ('MAQ-PESADA', 'Maquinaria Pesada', 10),
                        ('MAQ-LIVIANA', 'Maquinaria Liviana', 7),
                        ('HERR-MAYOR', 'Herramienta Mayor', 5),
                        ('VEHICULO', 'Vehiculo', 7),
                        ('EQUIPO-COMP', 'Equipo de Computacion', 3),
                        ('MOBILIARIO', 'Mobiliario', 7)
                )
                INSERT INTO public.""CategoriaActivo"" (""TenantId"", ""Nombre"", ""Codigo"", ""Descripcion"", ""VidaUtilAniosDefault"", ""bEsCategoriaSistema"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, c.""Nombre"", c.""Codigo"", 'Categoria base del sistema.', c.""Vida"", 1, 1, @Actor
                FROM categorias c
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""CategoriaActivo"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Nombre"")) = lower(trim(c.""Nombre""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await cn.ExecuteAsync(
            @"
                WITH estados(""Codigo"", ""Nombre"", ""Orden"", ""Final"", ""Color"") AS (
                    VALUES
                        ('DISPONIBLE', 'Disponible', 1, 0, '#198754'),
                        ('EN_REPARACION', 'En reparacion', 2, 0, '#ffc107'),
                        ('FUERA_SERVICIO', 'Fuera de servicio', 3, 0, '#fd7e14'),
                        ('DADO_DE_BAJA', 'Dado de baja', 4, 1, '#6c757d')
                )
                INSERT INTO public.""EstadoActivo"" (""TenantId"", ""Codigo"", ""Nombre"", ""Orden"", ""bEsEstadoSistema"", ""bEsEstadoFinal"", ""Color"", ""Descripcion"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, e.""Codigo"", e.""Nombre"", e.""Orden"", 1, e.""Final"", e.""Color"", 'Estado base del sistema.', 1, @Actor
                FROM estados e
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""EstadoActivo"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Codigo"")) = lower(trim(e.""Codigo""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await cn.ExecuteAsync(
            @"
                WITH turnos(""Codigo"", ""Nombre"", ""Descripcion"", ""Inicio"", ""Fin"", ""L"", ""M"", ""X"", ""J"", ""V"", ""S"", ""D"", ""Color"") AS (
                    VALUES
                        ('DIURNO', 'Turno Diurno', 'Turno lunes a viernes.', time '08:00', time '18:00', 1, 1, 1, 1, 1, 0, 0, '#0d6efd'),
                        ('SABADO_AM', 'Sabado Manana', 'Turno sabado por la manana.', time '08:00', time '13:00', 0, 0, 0, 0, 0, 1, 0, '#20c997')
                )
                INSERT INTO public.""HorarioTurno"" (
                    ""TenantId"", ""Codigo"", ""Nombre"", ""Descripcion"", ""HoraInicio"", ""HoraFin"",
                    ""bAplicaLunes"", ""bAplicaMartes"", ""bAplicaMiercoles"", ""bAplicaJueves"", ""bAplicaViernes"", ""bAplicaSabado"", ""bAplicaDomingo"",
                    ""bIncluyeFeriados"", ""Color"", ""bEsTurnoSistema"", ""bHabilitado"", ""UsuarioCreacion""
                )
                SELECT @TenantId, t.""Codigo"", t.""Nombre"", t.""Descripcion"", t.""Inicio"", t.""Fin"",
                       t.""L"", t.""M"", t.""X"", t.""J"", t.""V"", t.""S"", t.""D"",
                       0, t.""Color"", 1, 1, @Actor
                FROM turnos t
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""HorarioTurno"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Codigo"")) = lower(trim(t.""Codigo""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await cn.ExecuteAsync(
            @"
                WITH estados(""Codigo"", ""Nombre"", ""Color"", ""Orden"", ""Final"") AS (
                    VALUES
                        ('BORRADOR', 'Borrador', '#6c757d', 1, 0),
                        ('ENVIADA', 'Enviada', '#0d6efd', 2, 0),
                        ('RECIBIDA_PARCIAL', 'Recibida parcial', '#ffc107', 3, 0),
                        ('RECIBIDA_TOTAL', 'Recibida total', '#198754', 4, 1),
                        ('CANCELADA', 'Cancelada', '#dc3545', 5, 1)
                )
                INSERT INTO public.""EstadoOrdenCompra"" (""TenantId"", ""Codigo"", ""Nombre"", ""Color"", ""Orden"", ""bEsEstadoFinal"", ""bEsEstadoSistema"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, e.""Codigo"", e.""Nombre"", e.""Color"", e.""Orden"", e.""Final"", 1, 1, @Actor
                FROM estados e
                WHERE NOT EXISTS (
                    SELECT 1 FROM public.""EstadoOrdenCompra"" x
                    WHERE x.""TenantId"" = @TenantId AND lower(trim(x.""Codigo"")) = lower(trim(e.""Codigo""))
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);
    }

    private static async Task SembrarRolPermisoBaseAsync(IDbConnection cn, IDbTransaction tr, long tenantId, long actorUsuarioId)
    {
        await cn.ExecuteAsync(
            @"
                INSERT INTO public.""RolPermiso"" (""TenantId"", ""RolId"", ""PermisoId"", ""Scope"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, r.""Id"", p.""Id"", 'tenant', 1, @Actor
                FROM public.""Rol"" r
                CROSS JOIN public.""Permiso"" p
                WHERE r.""TenantId"" = @TenantId
                  AND r.""Codigo"" = 'ADMIN_TENANT'
                  AND COALESCE(r.""bHabilitado"", 1) = 1
                  AND COALESCE(p.""bHabilitado"", 1) = 1
                  AND NOT EXISTS (
                      SELECT 1
                      FROM public.""RolPermiso"" rp
                      WHERE rp.""RolId"" = r.""Id""
                        AND rp.""PermisoId"" = p.""Id""
                        AND rp.""Scope"" = 'tenant'
                        AND COALESCE(rp.""bHabilitado"", 1) = 1
                  )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);

        await cn.ExecuteAsync(
            @"
                WITH asignaciones(""RolCodigo"", ""CodigoPermiso"", ""Scope"") AS (
                    VALUES
                        ('COMERCIAL', 'cliente.view', 'tenant'),
                        ('COMERCIAL', 'cliente.create', 'tenant'),
                        ('COMERCIAL', 'cliente.edit', 'tenant'),
                        ('COMERCIAL', 'proveedor.view', 'tenant'),
                        ('COMERCIAL', 'giro.view', 'tenant'),
                        ('COMERCIAL', 'oportunidad.view', 'tenant'),
                        ('COMERCIAL', 'oportunidad.create', 'tenant'),
                        ('COMERCIAL', 'oportunidad.edit', 'tenant'),
                        ('COMERCIAL', 'oportunidad.close', 'tenant'),
                        ('COMERCIAL', 'cotizacion.view', 'tenant'),
                        ('COMERCIAL', 'cotizacion.create', 'tenant'),
                        ('COMERCIAL', 'cotizacion.edit', 'tenant'),
                        ('COMERCIAL', 'proyecto.view', 'tenant'),
                        ('COMERCIAL', 'adjunto.view', 'tenant'),
                        ('COMERCIAL', 'adjunto.upload', 'tenant'),

                        ('JEFE_TALLER', 'proyecto.view', 'tenant'),
                        ('JEFE_TALLER', 'proyecto.create', 'tenant'),
                        ('JEFE_TALLER', 'proyecto.edit', 'tenant'),
                        ('JEFE_TALLER', 'tareaProyecto.view', 'tenant'),
                        ('JEFE_TALLER', 'tareaProyecto.create', 'tenant'),
                        ('JEFE_TALLER', 'tareaProyecto.edit', 'tenant'),
                        ('JEFE_TALLER', 'ordenTrabajo.view', 'tenant'),
                        ('JEFE_TALLER', 'ordenTrabajo.create', 'tenant'),
                        ('JEFE_TALLER', 'ordenTrabajo.edit', 'tenant'),
                        ('JEFE_TALLER', 'ordenTrabajo.assign', 'tenant'),
                        ('JEFE_TALLER', 'bitacoraProyecto.view', 'tenant'),
                        ('JEFE_TALLER', 'bitacoraProyecto.create', 'tenant'),
                        ('JEFE_TALLER', 'bitacoraProyecto.edit', 'tenant'),
                        ('JEFE_TALLER', 'activo.view', 'tenant'),
                        ('JEFE_TALLER', 'machineBooking.view', 'tenant'),
                        ('JEFE_TALLER', 'machineBooking.create', 'tenant'),
                        ('JEFE_TALLER', 'machineUsage.view', 'tenant'),
                        ('JEFE_TALLER', 'adjunto.view', 'tenant'),
                        ('JEFE_TALLER', 'adjunto.upload', 'tenant'),

                        ('OPERARIO', 'proyecto.view', 'own'),
                        ('OPERARIO', 'ordenTrabajo.view', 'own'),
                        ('OPERARIO', 'bitacoraProyecto.view', 'own'),
                        ('OPERARIO', 'bitacoraProyecto.create', 'own'),
                        ('OPERARIO', 'machineUsage.view', 'own'),
                        ('OPERARIO', 'machineUsage.create', 'own'),
                        ('OPERARIO', 'adjunto.view', 'own'),
                        ('OPERARIO', 'adjunto.upload', 'own'),

                        ('COMPRADOR', 'proveedor.view', 'tenant'),
                        ('COMPRADOR', 'proveedor.create', 'tenant'),
                        ('COMPRADOR', 'proveedor.edit', 'tenant'),
                        ('COMPRADOR', 'material.view', 'tenant'),
                        ('COMPRADOR', 'materialProveedor.view', 'tenant'),
                        ('COMPRADOR', 'ordenCompra.view', 'tenant'),
                        ('COMPRADOR', 'ordenCompra.create', 'tenant'),
                        ('COMPRADOR', 'ordenCompra.edit', 'tenant'),
                        ('COMPRADOR', 'ordenCompra.send', 'tenant'),
                        ('COMPRADOR', 'recepcionOrdenCompra.view', 'tenant'),

                        ('BODEGUERO', 'bodega.view', 'tenant'),
                        ('BODEGUERO', 'bodega.create', 'tenant'),
                        ('BODEGUERO', 'bodega.edit', 'tenant'),
                        ('BODEGUERO', 'material.view', 'tenant'),
                        ('BODEGUERO', 'movimientoStock.view', 'tenant'),
                        ('BODEGUERO', 'movimientoStock.create', 'tenant'),
                        ('BODEGUERO', 'tomaInventario.view', 'tenant'),
                        ('BODEGUERO', 'tomaInventario.create', 'tenant'),
                        ('BODEGUERO', 'recepcionOrdenCompra.view', 'tenant'),
                        ('BODEGUERO', 'recepcionOrdenCompra.create', 'tenant'),
                        ('BODEGUERO', 'valeBodega.view', 'tenant'),
                        ('BODEGUERO', 'valeBodega.create', 'tenant'),
                        ('BODEGUERO', 'valeBodega.dispatch', 'tenant'),

                        ('CONTADOR', 'proyecto.view', 'tenant'),
                        ('CONTADOR', 'referenciaPresupuesto.view', 'tenant'),
                        ('CONTADOR', 'facturaSubcontrato.view', 'tenant'),
                        ('CONTADOR', 'facturaSubcontrato.approve', 'tenant'),
                        ('CONTADOR', 'facturaCliente.view', 'tenant'),
                        ('CONTADOR', 'facturaCliente.create', 'tenant'),
                        ('CONTADOR', 'facturaCliente.pay', 'tenant'),
                        ('CONTADOR', 'ordenCompra.view', 'tenant'),
                        ('CONTADOR', 'auditLog.view', 'tenant')
                )
                INSERT INTO public.""RolPermiso"" (""TenantId"", ""RolId"", ""PermisoId"", ""Scope"", ""bHabilitado"", ""UsuarioCreacion"")
                SELECT @TenantId, r.""Id"", p.""Id"", a.""Scope"", 1, @Actor
                FROM asignaciones a
                INNER JOIN public.""Rol"" r
                    ON r.""TenantId"" = @TenantId
                   AND r.""Codigo"" = a.""RolCodigo""
                   AND COALESCE(r.""bHabilitado"", 1) = 1
                INNER JOIN public.""Permiso"" p
                    ON lower(trim(p.""Codigo"")) = lower(trim(a.""CodigoPermiso""))
                   AND COALESCE(p.""bHabilitado"", 1) = 1
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM public.""RolPermiso"" rp
                    WHERE rp.""RolId"" = r.""Id""
                      AND rp.""PermisoId"" = p.""Id""
                      AND rp.""Scope"" = a.""Scope""
                      AND COALESCE(rp.""bHabilitado"", 1) = 1
                )",
            new { TenantId = tenantId, Actor = actorUsuarioId },
            tr);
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
