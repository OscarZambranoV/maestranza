using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IProyectoFlujoServicio
{
    Task<IReadOnlyList<ProyectoFlujoListItemDto>> ListarAsync(long tenantId, int maxFilas, CancellationToken cancellationToken = default);

    Task<ProyectoDashboardDto> ObtenerDashboardAsync(long tenantId, long usuarioId, bool esAdminEmpresa, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProyectoFaseResumenDto>> ObtenerFasesAsync(long tenantId, string flujoId, CancellationToken cancellationToken = default);

    Task<ProyectoDetalleFaseDto?> ObtenerDetalleFaseAsync(long tenantId, string flujoId, string tipo, CancellationToken cancellationToken = default);

    Task<ProyectoCatalogosDto> ObtenerCatalogosAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> IniciarConOportunidadAsync(ProyectoIniciarOportunidadParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> IniciarConCotizacionDirectaAsync(ProyectoIniciarCotizacionDirectaParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EnviarAprobacionOportunidadAsync(ProyectoAccionOportunidadParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> AprobarOportunidadAsync(ProyectoAccionOportunidadParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> RechazarOportunidadAsync(ProyectoAccionOportunidadParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> CrearCotizacionDesdeOportunidadAsync(ProyectoAccionOportunidadParametros p, CancellationToken cancellationToken = default);
}

public sealed class ProyectoFlujoServicio : IProyectoFlujoServicio
{
    private readonly IProyectoFlujoRepositorio _repo;
    private readonly IDbSession _session;

    public ProyectoFlujoServicio(IProyectoFlujoRepositorio repo, IDbSession session)
    {
        _repo = repo;
        _session = session;
    }

    public Task<IReadOnlyList<ProyectoFlujoListItemDto>> ListarAsync(long tenantId, int maxFilas, CancellationToken cancellationToken = default) =>
        _repo.ListarAsync(tenantId, maxFilas, cancellationToken);

    public async Task<ProyectoDashboardDto> ObtenerDashboardAsync(long tenantId, long usuarioId, bool esAdminEmpresa, CancellationToken cancellationToken = default)
    {
        var metricas = await _repo.ObtenerMetricasDashboardAsync(tenantId, usuarioId, esAdminEmpresa, cancellationToken);
        var pendientes = await _repo.ListarPendientesAprobacionAsync(tenantId, usuarioId, esAdminEmpresa, 50, cancellationToken);
        var recientes = await _repo.ListarAsync(tenantId, 10, cancellationToken);
        return new ProyectoDashboardDto
        {
            Metricas = metricas,
            PendientesAprobacion = pendientes,
            Recientes = recientes
        };
    }

    public Task<IReadOnlyList<ProyectoFaseResumenDto>> ObtenerFasesAsync(long tenantId, string flujoId, CancellationToken cancellationToken = default) =>
        _repo.ObtenerFasesAsync(tenantId, flujoId, cancellationToken);

    public async Task<ProyectoDetalleFaseDto?> ObtenerDetalleFaseAsync(long tenantId, string flujoId, string tipo, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(flujoId) || string.IsNullOrWhiteSpace(tipo))
        {
            return null;
        }

        var data = await _repo.ObtenerDetalleFaseAsync(tenantId, flujoId.Trim(), tipo.Trim(), cancellationToken);
        return data is null ? null : new ProyectoDetalleFaseDto { Tipo = tipo.Trim(), Data = data };
    }

    public async Task<ProyectoCatalogosDto> ObtenerCatalogosAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        var clientes = await _repo.ListarClientesAsync(tenantId, cancellationToken);
        var origenes = await _repo.ListarOrigenesAsync(tenantId, cancellationToken);
        var departamentos = await _repo.ListarDepartamentosAsync(tenantId, cancellationToken);
        var usuarios = await _repo.ListarUsuariosAsync(tenantId, cancellationToken);
        return new ProyectoCatalogosDto { Clientes = clientes, Origenes = origenes, Departamentos = departamentos, Usuarios = usuarios };
    }

    public async Task<ResultadoServicio<long>> IniciarConOportunidadAsync(ProyectoIniciarOportunidadParametros p, CancellationToken cancellationToken = default)
    {
        var titulo = (p.Titulo ?? string.Empty).Trim();
        if (titulo.Length == 0)
        {
            return ResultadoServicio<long>.Fail("Debe ingresar el titulo.");
        }

        if (p.ClienteId <= 0)
        {
            return ResultadoServicio<long>.Fail("Debe seleccionar un cliente.");
        }

        if (p.OrigenOportunidadId <= 0)
        {
            return ResultadoServicio<long>.Fail("Debe seleccionar el origen de la oportunidad.");
        }

        if (p.FechaEstimadaInicio.HasValue && p.FechaEstimadaEntrega.HasValue
            && p.FechaEstimadaEntrega.Value < p.FechaEstimadaInicio.Value)
        {
            return ResultadoServicio<long>.Fail("La fecha estimada de entrega no puede ser anterior a la fecha de inicio.");
        }

        if (!await _repo.ExisteClienteAsync(p.TenantId, p.ClienteId, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("El cliente no existe o no pertenece a la empresa actual.");
        }

        if (!await _repo.ExisteOrigenAsync(p.TenantId, p.OrigenOportunidadId, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("El origen seleccionado no es valido.");
        }

        var estadoBorradorId = await _repo.ObtenerEstadoOportunidadIdPorCodigoAsync(p.TenantId, "BORRADOR", cancellationToken);
        if (!estadoBorradorId.HasValue)
        {
            return ResultadoServicio<long>.Fail("No existe el estado BORRADOR de oportunidad para esta empresa.");
        }

        var estadoEnFlujo = await _repo.ObtenerEstadoOportunidadIdPorCodigoAsync(p.TenantId, "ENFLUJOAPROBACION", cancellationToken);
        if (!estadoEnFlujo.HasValue)
        {
            return ResultadoServicio<long>.Fail("Falta el estado de oportunidad ENFLUJOAPROBACION.");
        }

        var etapasResult = await ObtenerEtapasParaAprobacionAsync(p.TenantId, p.DepartamentoId, cancellationToken);
        if (!etapasResult.Success || etapasResult.Data is null)
        {
            return ResultadoServicio<long>.Fail(etapasResult.Error ?? "No se pudo preparar la ruta de aprobacion.");
        }

        return await EnTransaccionAsync(async () =>
        {
            var expedienteId = await _repo.CrearExpedienteComercialAsync(new ExpedienteComercialCrearRow
            {
                TenantId = p.TenantId,
                ClienteId = p.ClienteId,
                ResponsableId = p.UsuarioAccion,
                Titulo = titulo,
                Descripcion = TrimOrNull(p.Descripcion),
                UsuarioAccion = p.UsuarioAccion
            }, cancellationToken);

            var oportunidadParametros = new ProyectoIniciarOportunidadParametros
            {
                TenantId = p.TenantId,
                UsuarioAccion = p.UsuarioAccion,
                ExpedienteComercialId = expedienteId,
                ClienteId = p.ClienteId,
                Titulo = titulo,
                Descripcion = TrimOrNull(p.Descripcion),
                OrigenOportunidadId = p.OrigenOportunidadId,
                DepartamentoId = p.DepartamentoId,
                OrigenDetalle = TrimOrNull(p.OrigenDetalle),
                CodigoReferencia = TrimOrNull(p.CodigoReferencia),
                ContactoNombre = TrimOrNull(p.ContactoNombre),
                TelefonoContacto = TrimOrNull(p.TelefonoContacto),
                MontoEstimadoCliente = p.MontoEstimadoCliente,
                CostoEstimadoInterno = p.CostoEstimadoInterno,
                PlazoRespuesta = p.PlazoRespuesta,
                PlazoEjecucionDiasHabiles = p.PlazoEjecucionDiasHabiles,
                FechaEstimadaInicio = p.FechaEstimadaInicio,
                FechaEstimadaEntrega = p.FechaEstimadaEntrega
            };

            var oportunidadId = await _repo.InsertarOportunidadAsync(oportunidadParametros, estadoBorradorId.Value, cancellationToken);
            var codigo = ConstruirCodigo("OP", oportunidadId, 40);
            await _repo.ActualizarCodigoOportunidadAsync(p.TenantId, oportunidadId, codigo, p.UsuarioAccion, cancellationToken);
            var flujoId = await _repo.CrearFlujoAprobacionAsync(p.TenantId, oportunidadId, p.UsuarioAccion, cancellationToken);
            await _repo.InsertarPasosAprobacionAsync(p.TenantId, flujoId, etapasResult.Data, p.UsuarioAccion, cancellationToken);
            await _repo.ActualizarEstadoOportunidadAsync(p.TenantId, oportunidadId, estadoEnFlujo.Value, p.UsuarioAccion, cancellationToken);
            return ResultadoServicio<long>.Ok(expedienteId);
        });
    }

    public async Task<ResultadoServicio<long>> IniciarConCotizacionDirectaAsync(ProyectoIniciarCotizacionDirectaParametros p, CancellationToken cancellationToken = default)
    {
        var titulo = (p.Titulo ?? string.Empty).Trim();
        if (titulo.Length == 0)
        {
            return ResultadoServicio<long>.Fail("Debe ingresar el titulo.");
        }

        if (p.ClienteId <= 0)
        {
            return ResultadoServicio<long>.Fail("Debe seleccionar un cliente.");
        }

        if (p.ValidezDias <= 0)
        {
            return ResultadoServicio<long>.Fail("La validez debe ser mayor a cero.");
        }

        if (p.TotalEstimado < 0)
        {
            return ResultadoServicio<long>.Fail("El total estimado no puede ser negativo.");
        }

        if (p.FechaEstimadaInicio.HasValue && p.FechaEstimadaEntrega.HasValue
            && p.FechaEstimadaEntrega.Value < p.FechaEstimadaInicio.Value)
        {
            return ResultadoServicio<long>.Fail("La fecha estimada de entrega no puede ser anterior a la fecha de inicio.");
        }

        if (!await _repo.ExisteClienteAsync(p.TenantId, p.ClienteId, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("El cliente no existe o no pertenece a la empresa actual.");
        }

        if (!await _repo.SoportaClienteEnCotizacionAsync(cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Falta aplicar la migracion sql/06-cotizacion-cliente-directa.sql para asociar ClienteId a Cotizacion.");
        }

        var total = Math.Round(p.TotalEstimado, 2);
        var subtotal = total > 0 ? Math.Round(total / 1.19m, 2) : 0m;
        var iva = total > 0 ? total - subtotal : 0m;
        var normalized = new ProyectoIniciarCotizacionDirectaParametros
        {
            TenantId = p.TenantId,
            UsuarioAccion = p.UsuarioAccion,
            ClienteId = p.ClienteId,
            Titulo = titulo,
            Descripcion = TrimOrNull(p.Descripcion),
            ValidezDias = p.ValidezDias,
            FechaEstimadaInicio = p.FechaEstimadaInicio,
            FechaEstimadaEntrega = p.FechaEstimadaEntrega,
            FormaPago = TrimOrNull(p.FormaPago),
            TotalEstimado = total
        };

        return await EnTransaccionAsync(async () =>
        {
            var expedienteId = await _repo.CrearExpedienteComercialAsync(new ExpedienteComercialCrearRow
            {
                TenantId = p.TenantId,
                ClienteId = p.ClienteId,
                ResponsableId = p.UsuarioAccion,
                Titulo = titulo,
                Descripcion = TrimOrNull(p.Descripcion),
                UsuarioAccion = p.UsuarioAccion
            }, cancellationToken);

            normalized = new ProyectoIniciarCotizacionDirectaParametros
            {
                TenantId = normalized.TenantId,
                UsuarioAccion = normalized.UsuarioAccion,
                ExpedienteComercialId = expedienteId,
                ClienteId = normalized.ClienteId,
                Titulo = normalized.Titulo,
                Descripcion = normalized.Descripcion,
                ValidezDias = normalized.ValidezDias,
                FechaEstimadaInicio = normalized.FechaEstimadaInicio,
                FechaEstimadaEntrega = normalized.FechaEstimadaEntrega,
                FormaPago = normalized.FormaPago,
                TotalEstimado = normalized.TotalEstimado
            };

            var cotizacionId = await _repo.CrearCotizacionDirectaAsync(normalized, subtotal, iva, cancellationToken);
            var codigo = ConstruirCodigo("COT", cotizacionId, 60) + "-V1";
            await _repo.ActualizarCodigoCotizacionAsync(p.TenantId, cotizacionId, codigo, p.UsuarioAccion, cancellationToken);
            return ResultadoServicio<long>.Ok(expedienteId);
        });
    }

    public async Task<ResultadoServicio<bool>> EnviarAprobacionOportunidadAsync(ProyectoAccionOportunidadParametros p, CancellationToken cancellationToken = default)
    {
        var validacion = await ValidarOportunidad(p, cancellationToken);
        if (!validacion.Success)
        {
            return ResultadoServicio<bool>.Fail(validacion.Error!);
        }

        if (await _repo.ExisteFlujoAprobacionActivoAsync(p.TenantId, p.OportunidadId, cancellationToken))
        {
            return ResultadoServicio<bool>.Fail("La oportunidad ya tiene un flujo de aprobacion activo.");
        }

        var estadoEnFlujo = await _repo.ObtenerEstadoOportunidadIdPorCodigoAsync(p.TenantId, "ENFLUJOAPROBACION", cancellationToken);
        if (!estadoEnFlujo.HasValue)
        {
            return ResultadoServicio<bool>.Fail("Falta el estado de oportunidad ENFLUJOAPROBACION.");
        }

        var etapasResult = await ObtenerEtapasParaAprobacionAsync(
            p.TenantId,
            await _repo.ObtenerDepartamentoOportunidadAsync(p.TenantId, p.OportunidadId, cancellationToken),
            cancellationToken);
        if (!etapasResult.Success || etapasResult.Data is null)
        {
            return ResultadoServicio<bool>.Fail(etapasResult.Error ?? "No se pudo preparar la ruta de aprobacion.");
        }

        return await EnTransaccionAsync(async () =>
        {
            var flujoId = await _repo.CrearFlujoAprobacionAsync(p.TenantId, p.OportunidadId, p.UsuarioAccion, cancellationToken);
            await _repo.InsertarPasosAprobacionAsync(p.TenantId, flujoId, etapasResult.Data, p.UsuarioAccion, cancellationToken);
            await _repo.ActualizarEstadoOportunidadAsync(p.TenantId, p.OportunidadId, estadoEnFlujo.Value, p.UsuarioAccion, cancellationToken);
            return ResultadoServicio<bool>.Ok(true);
        });
    }

    public async Task<ResultadoServicio<bool>> AprobarOportunidadAsync(ProyectoAccionOportunidadParametros p, CancellationToken cancellationToken = default)
    {
        var paso = await _repo.ObtenerPasoPendienteActualAsync(p.TenantId, p.OportunidadId, cancellationToken);
        if (paso is null)
        {
            return ResultadoServicio<bool>.Fail("No existe un paso pendiente para aprobar.");
        }

        if (!await _repo.UsuarioPuedeAprobarPasoAsync(p.TenantId, paso.PasoId, p.UsuarioAccion, p.EsAdministrador, cancellationToken))
        {
            return ResultadoServicio<bool>.Fail("Solo el jefe del departamento, el rol requerido o un administrador puede aprobar este paso.");
        }

        var estadoAprobada = await _repo.ObtenerEstadoOportunidadIdPorCodigoAsync(p.TenantId, "APROBADA", cancellationToken);
        if (!estadoAprobada.HasValue)
        {
            return ResultadoServicio<bool>.Fail("No existe el estado APROBADA de oportunidad.");
        }

        return await EnTransaccionAsync(async () =>
        {
            await _repo.AprobarPasoAsync(p.TenantId, paso.PasoId, p.UsuarioAccion, p.Comentario, cancellationToken);
            var quedanPendientes = await _repo.TienePasosPendientesAsync(p.TenantId, paso.FlujoId, cancellationToken);
            if (!quedanPendientes)
            {
                await _repo.CerrarFlujoAprobacionAsync(p.TenantId, paso.FlujoId, "Aprobado", p.Comentario, p.UsuarioAccion, cancellationToken);
                await _repo.ActualizarEstadoOportunidadAsync(p.TenantId, p.OportunidadId, estadoAprobada.Value, p.UsuarioAccion, cancellationToken);
            }

            return ResultadoServicio<bool>.Ok(true);
        });
    }

    public async Task<ResultadoServicio<bool>> RechazarOportunidadAsync(ProyectoAccionOportunidadParametros p, CancellationToken cancellationToken = default)
    {
        var paso = await _repo.ObtenerPasoPendienteActualAsync(p.TenantId, p.OportunidadId, cancellationToken);
        if (paso is null)
        {
            return ResultadoServicio<bool>.Fail("No existe un paso pendiente para rechazar.");
        }

        if (!await _repo.UsuarioPuedeAprobarPasoAsync(p.TenantId, paso.PasoId, p.UsuarioAccion, p.EsAdministrador, cancellationToken))
        {
            return ResultadoServicio<bool>.Fail("Solo el jefe del departamento, el rol requerido o un administrador puede rechazar este paso.");
        }

        var estadoBorrador = await _repo.ObtenerEstadoOportunidadIdPorCodigoAsync(p.TenantId, "BORRADOR", cancellationToken);
        if (!estadoBorrador.HasValue)
        {
            return ResultadoServicio<bool>.Fail("No existe el estado BORRADOR de oportunidad.");
        }

        return await EnTransaccionAsync(async () =>
        {
            await _repo.RechazarPasoAsync(p.TenantId, paso.PasoId, p.UsuarioAccion, p.Comentario, cancellationToken);
            await _repo.CerrarFlujoAprobacionAsync(p.TenantId, paso.FlujoId, "Rechazado", p.Comentario, p.UsuarioAccion, cancellationToken);
            await _repo.ActualizarEstadoOportunidadAsync(p.TenantId, p.OportunidadId, estadoBorrador.Value, p.UsuarioAccion, cancellationToken);
            return ResultadoServicio<bool>.Ok(true);
        });
    }

    public async Task<ResultadoServicio<long>> CrearCotizacionDesdeOportunidadAsync(ProyectoAccionOportunidadParametros p, CancellationToken cancellationToken = default)
    {
        var validacion = await ValidarOportunidad(p, cancellationToken);
        if (!validacion.Success)
        {
            return ResultadoServicio<long>.Fail(validacion.Error!);
        }

        var flujo = await _repo.ObtenerFlujoAsync(p.TenantId, $"OP-{p.OportunidadId}", cancellationToken);
        if (!string.Equals(flujo?.EstadoFlujoAprobacion, "Aprobado", StringComparison.OrdinalIgnoreCase))
        {
            return ResultadoServicio<long>.Fail("La oportunidad debe estar aprobada por administracion antes de crear la cotizacion.");
        }

        var yaExiste = await _repo.ObtenerCotizacionPorOportunidadAsync(p.TenantId, p.OportunidadId, cancellationToken);
        if (yaExiste.HasValue)
        {
            return ResultadoServicio<long>.Ok(yaExiste.Value);
        }

        return await EnTransaccionAsync(async () =>
        {
            var cotizacionId = await _repo.CrearCotizacionDesdeOportunidadAsync(p.TenantId, p.OportunidadId, p.UsuarioAccion, cancellationToken);
            var codigo = ConstruirCodigo("COT", cotizacionId, 60) + "-V1";
            await _repo.ActualizarCodigoCotizacionAsync(p.TenantId, cotizacionId, codigo, p.UsuarioAccion, cancellationToken);
            return ResultadoServicio<long>.Ok(cotizacionId);
        });
    }

    private async Task<ResultadoServicio<bool>> ValidarOportunidad(ProyectoAccionOportunidadParametros p, CancellationToken cancellationToken)
    {
        if (p.OportunidadId <= 0)
        {
            return ResultadoServicio<bool>.Fail("Debe indicar la oportunidad.");
        }

        if (!await _repo.ExisteOportunidadAsync(p.TenantId, p.OportunidadId, cancellationToken))
        {
            return ResultadoServicio<bool>.Fail("La oportunidad no existe o no pertenece a la empresa actual.");
        }

        return ResultadoServicio<bool>.Ok(true);
    }

    private async Task<ResultadoServicio<IReadOnlyList<ProyectoEtapaAprobacionRow>>> ObtenerEtapasParaAprobacionAsync(
        long tenantId,
        long? departamentoId,
        CancellationToken cancellationToken)
    {
        var etapas = await _repo.ListarEtapasAprobacionAsync(tenantId, cancellationToken);
        if (etapas.Count > 0)
        {
            return ResultadoServicio<IReadOnlyList<ProyectoEtapaAprobacionRow>>.Ok(etapas);
        }

        if (!departamentoId.HasValue || departamentoId.Value <= 0)
        {
            return ResultadoServicio<IReadOnlyList<ProyectoEtapaAprobacionRow>>.Fail(
                "Debe configurar una ruta de aprobacion o indicar el departamento aprobador de la oportunidad.");
        }

        return ResultadoServicio<IReadOnlyList<ProyectoEtapaAprobacionRow>>.Ok(new[]
        {
            new ProyectoEtapaAprobacionRow
            {
                Orden = 1,
                DepartamentoId = departamentoId.Value,
                RolRequeridoId = null,
                bEsObligatoria = true
            }
        });
    }

    private async Task<ResultadoServicio<T>> EnTransaccionAsync<T>(Func<Task<ResultadoServicio<T>>> accion)
    {
        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            var result = await accion();
            if (started)
            {
                if (result.Success)
                {
                    _session.Commit();
                }
                else
                {
                    _session.Rollback();
                }
            }

            return result;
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

    private static string ConstruirCodigo(string prefijo, long id, int maxLength)
    {
        var codigo = $"{prefijo}-{DateTime.Now:yyyy}-{id:D8}";
        return codigo.Length <= maxLength ? codigo : codigo[..maxLength];
    }

    private static string? TrimOrNull(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}
