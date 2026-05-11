using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface ICotizacionServicio
{
    Task<IReadOnlyList<CotizacionListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);
    Task<CotizacionDetalleDto?> ObtenerAsync(long tenantId, long cotizacionId, CancellationToken cancellationToken = default);
    Task<CotizacionCatalogosDto> ObtenerCatalogosAsync(long tenantId, CancellationToken cancellationToken = default);
    Task<ResultadoServicio<bool>> GuardarCabeceraAsync(CotizacionSaveRow row, CancellationToken cancellationToken = default);
    Task<ResultadoServicio<long>> GuardarLineaAsync(LineaCotizacionSaveRow row, CancellationToken cancellationToken = default);
    Task<ResultadoServicio<bool>> EliminarLineaAsync(long tenantId, long lineaId, long usuarioAccion, CancellationToken cancellationToken = default);
    Task<ResultadoServicio<bool>> EnviarClienteAsync(long tenantId, long cotizacionId, long usuarioAccion, CancellationToken cancellationToken = default);
    Task<ResultadoServicio<bool>> EnviarAEvaluacionAsync(long tenantId, long cotizacionId, long usuarioAccion, CancellationToken cancellationToken = default);
    Task<ResultadoServicio<bool>> AprobarInternaAsync(long tenantId, long cotizacionId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default);
    Task<ResultadoServicio<bool>> RechazarInternaAsync(long tenantId, long cotizacionId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default);
    Task<ResultadoServicio<long>> AdjudicarYCrearProyectoAsync(long tenantId, long cotizacionId, long jefeProyectoId, long usuarioAccion, CancellationToken cancellationToken = default);
    Task<ResultadoServicio<bool>> RegistrarRespuestaClienteAsync(long tenantId, long cotizacionId, bool aceptada, long jefeProyectoId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class CotizacionServicio : ICotizacionServicio
{
    private static readonly string[] TiposLineaValidos = { "Material", "ManoObra", "Subcontrato", "Consumible", "Indirecto" };
    private static readonly string[] FuentesPrecioValidas = { "Catalogo", "CotizacionProveedor", "Historico", "Manual" };

    private readonly ICotizacionRepositorio _repo;
    private readonly IDbSession _session;

    public CotizacionServicio(ICotizacionRepositorio repo, IDbSession session)
    {
        _repo = repo;
        _session = session;
    }

    public Task<IReadOnlyList<CotizacionListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repo.ListarAsync(tenantId, cancellationToken);

    public Task<CotizacionDetalleDto?> ObtenerAsync(long tenantId, long cotizacionId, CancellationToken cancellationToken = default) =>
        cotizacionId <= 0 ? Task.FromResult<CotizacionDetalleDto?>(null) : _repo.ObtenerAsync(tenantId, cotizacionId, cancellationToken);

    public Task<CotizacionCatalogosDto> ObtenerCatalogosAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repo.ObtenerCatalogosAsync(tenantId, cancellationToken);

    public async Task<ResultadoServicio<bool>> GuardarCabeceraAsync(CotizacionSaveRow row, CancellationToken cancellationToken = default)
    {
        if (row.IdCotizacion <= 0) return ResultadoServicio<bool>.Fail("Debe indicar la cotizacion.");
        if (string.IsNullOrWhiteSpace(row.Titulo)) return ResultadoServicio<bool>.Fail("El titulo es obligatorio.");
        if (row.ValidezDias <= 0) return ResultadoServicio<bool>.Fail("La validez debe ser mayor a cero.");
        if (row.TasaIVA < 0) return ResultadoServicio<bool>.Fail("La tasa IVA no puede ser negativa.");
        if (row.FechaEstimadaInicio.HasValue && row.FechaEstimadaEntrega.HasValue && row.FechaEstimadaEntrega.Value.Date < row.FechaEstimadaInicio.Value.Date)
            return ResultadoServicio<bool>.Fail("La entrega estimada no puede ser anterior al inicio.");

        return await EnTransaccionAsync(async () =>
        {
            var rows = await _repo.ActualizarCabeceraAsync(row.WithTrim(), cancellationToken);
            if (rows <= 0) return ResultadoServicio<bool>.Fail("No se encontro la cotizacion o su estado no permite editar.");
            await _repo.RecalcularTotalesAsync(row.TenantId, row.IdCotizacion, row.UsuarioAccion, cancellationToken);
            return ResultadoServicio<bool>.Ok(true);
        });
    }

    public async Task<ResultadoServicio<long>> GuardarLineaAsync(LineaCotizacionSaveRow row, CancellationToken cancellationToken = default)
    {
        var tipo = (row.TipoLinea ?? string.Empty).Trim();
        if (!TiposLineaValidos.Contains(tipo)) return ResultadoServicio<long>.Fail("Tipo de linea no valido.");
        if (string.IsNullOrWhiteSpace(row.Descripcion)) return ResultadoServicio<long>.Fail("La descripcion es obligatoria.");
        if (row.CotizacionId <= 0) return ResultadoServicio<long>.Fail("Debe indicar la cotizacion.");
        if (row.UnidadMedidaId <= 0) return ResultadoServicio<long>.Fail("Debe seleccionar unidad de medida.");
        if (row.Cantidad <= 0) return ResultadoServicio<long>.Fail("La cantidad debe ser mayor a cero.");
        if (row.PrecioUnitario < 0) return ResultadoServicio<long>.Fail("El precio unitario no puede ser negativo.");
        if (row.MermaPorcentaje < 0 || row.DescuentoPorcentaje < 0) return ResultadoServicio<long>.Fail("Los porcentajes no pueden ser negativos.");

        var fuente = string.IsNullOrWhiteSpace(row.FuentePrecio) ? null : row.FuentePrecio.Trim();
        if (fuente is not null && !FuentesPrecioValidas.Contains(fuente)) return ResultadoServicio<long>.Fail("Fuente de precio no valida.");

        var subtotalBruto = row.Cantidad * row.PrecioUnitario;
        var subtotalMerma = subtotalBruto * (1 + row.MermaPorcentaje / 100m);
        var subtotal = Math.Round(subtotalMerma * (1 - row.DescuentoPorcentaje / 100m), 2);

        var normalized = new LineaCotizacionSaveRow
        {
            IdLineaCotizacion = row.IdLineaCotizacion,
            TenantId = row.TenantId,
            CotizacionId = row.CotizacionId,
            UsuarioAccion = row.UsuarioAccion,
            Orden = row.Orden <= 0 ? 1 : row.Orden,
            TipoLinea = tipo,
            Descripcion = row.Descripcion.Trim(),
            MaterialId = tipo is "Material" or "Consumible" ? row.MaterialId : null,
            CategoriaManoObraId = tipo == "ManoObra" ? row.CategoriaManoObraId : null,
            ProveedorId = tipo == "Subcontrato" ? row.ProveedorId : null,
            UnidadMedidaId = row.UnidadMedidaId,
            Cantidad = row.Cantidad,
            PrecioUnitario = row.PrecioUnitario,
            MermaPorcentaje = row.MermaPorcentaje,
            DescuentoPorcentaje = row.DescuentoPorcentaje,
            Subtotal = subtotal,
            FuentePrecio = fuente,
            Supuestos = TrimOrNull(row.Supuestos),
            Notas = TrimOrNull(row.Notas)
        };

        return await EnTransaccionAsync(async () =>
        {
            var id = await _repo.GuardarLineaAsync(normalized, cancellationToken);
            await _repo.RecalcularTotalesAsync(row.TenantId, row.CotizacionId, row.UsuarioAccion, cancellationToken);
            return ResultadoServicio<long>.Ok(id);
        });
    }

    public async Task<ResultadoServicio<bool>> EliminarLineaAsync(long tenantId, long lineaId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        if (lineaId <= 0) return ResultadoServicio<bool>.Fail("Identificador invalido.");
        return await EnTransaccionAsync(async () =>
        {
            var rows = await _repo.EliminarLineaAsync(tenantId, lineaId, usuarioAccion, cancellationToken);
            return rows > 0 ? ResultadoServicio<bool>.Ok(true) : ResultadoServicio<bool>.Fail("No se encontro la linea.");
        });
    }

    public async Task<ResultadoServicio<bool>> EnviarClienteAsync(long tenantId, long cotizacionId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        var cot = await _repo.ObtenerAsync(tenantId, cotizacionId, cancellationToken);
        if (cot is null) return ResultadoServicio<bool>.Fail("No se encontro la cotizacion.");
        if (cot.Lineas.Count == 0) return ResultadoServicio<bool>.Fail("Agregue al menos una linea antes de enviar.");
        if (!await _repo.TieneAprobacionInternaAsync(tenantId, cotizacionId, cancellationToken))
            return ResultadoServicio<bool>.Fail("La cotizacion debe ser aprobada internamente antes de enviar al cliente.");
        var rows = await _repo.CambiarEstadoAsync(tenantId, cotizacionId, "Enviada", usuarioAccion, cancellationToken);
        return rows > 0 ? ResultadoServicio<bool>.Ok(true) : ResultadoServicio<bool>.Fail("No se pudo enviar la cotizacion.");
    }

    public async Task<ResultadoServicio<bool>> EnviarAEvaluacionAsync(long tenantId, long cotizacionId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        var cot = await _repo.ObtenerAsync(tenantId, cotizacionId, cancellationToken);
        if (cot is null) return ResultadoServicio<bool>.Fail("No se encontro la cotizacion.");
        if (cot.Lineas.Count == 0) return ResultadoServicio<bool>.Fail("Agregue al menos una linea antes de enviar a evaluacion.");
        var rows = await _repo.EnviarAEvaluacionAsync(tenantId, cotizacionId, usuarioAccion, cancellationToken);
        return rows > 0 ? ResultadoServicio<bool>.Ok(true) : ResultadoServicio<bool>.Fail("No se pudo enviar a evaluacion. Verifique que la cotizacion este en Borrador.");
    }

    public async Task<ResultadoServicio<bool>> AprobarInternaAsync(long tenantId, long cotizacionId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default)
    {
        var cot = await _repo.ObtenerAsync(tenantId, cotizacionId, cancellationToken);
        if (cot is null) return ResultadoServicio<bool>.Fail("No se encontro la cotizacion.");
        var rows = await _repo.AprobarInternaAsync(tenantId, cotizacionId, usuarioAccion, comentario, cancellationToken);
        return rows > 0 ? ResultadoServicio<bool>.Ok(true) : ResultadoServicio<bool>.Fail("No se pudo aprobar. Verifique que la cotizacion este en EnEvaluacion.");
    }

    public async Task<ResultadoServicio<bool>> RechazarInternaAsync(long tenantId, long cotizacionId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default)
    {
        var cot = await _repo.ObtenerAsync(tenantId, cotizacionId, cancellationToken);
        if (cot is null) return ResultadoServicio<bool>.Fail("No se encontro la cotizacion.");
        var rows = await _repo.RechazarInternaAsync(tenantId, cotizacionId, usuarioAccion, comentario, cancellationToken);
        return rows > 0 ? ResultadoServicio<bool>.Ok(true) : ResultadoServicio<bool>.Fail("No se pudo rechazar. Verifique que la cotizacion este en EnEvaluacion.");
    }

    public async Task<ResultadoServicio<long>> AdjudicarYCrearProyectoAsync(long tenantId, long cotizacionId, long jefeProyectoId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        if (jefeProyectoId <= 0) return ResultadoServicio<long>.Fail("Debe seleccionar jefe de proyecto.");
        var cot = await _repo.ObtenerAsync(tenantId, cotizacionId, cancellationToken);
        if (cot is null) return ResultadoServicio<long>.Fail("No se encontro la cotizacion.");
        if (cot.Lineas.Count == 0) return ResultadoServicio<long>.Fail("Agregue al menos una linea antes de adjudicar.");
        if (cot.ClienteId <= 0) return ResultadoServicio<long>.Fail("La cotizacion no tiene cliente asociado.");

        return await EnTransaccionAsync(async () =>
        {
            await _repo.CambiarEstadoAsync(tenantId, cotizacionId, "Adjudicada", usuarioAccion, cancellationToken);
            var existente = await _repo.ObtenerProyectoPorCotizacionAsync(tenantId, cotizacionId, cancellationToken);
            if (existente.HasValue) return ResultadoServicio<long>.Ok(existente.Value);

            var proyectoId = await _repo.CrearProyectoDesdeCotizacionAsync(tenantId, cotizacionId, jefeProyectoId, usuarioAccion, cancellationToken);
            await _repo.SembrarPlanificacionInicialAsync(tenantId, proyectoId, usuarioAccion, cancellationToken);

            if (cot.OportunidadId.HasValue)
            {
                await _repo.CerrarOportunidadComoGanadaAsync(tenantId, cot.OportunidadId.Value, usuarioAccion, cancellationToken);
            }

            return ResultadoServicio<long>.Ok(proyectoId);
        });
    }

    public async Task<ResultadoServicio<bool>> RegistrarRespuestaClienteAsync(long tenantId, long cotizacionId, bool aceptada, long jefeProyectoId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        var cot = await _repo.ObtenerAsync(tenantId, cotizacionId, cancellationToken);
        if (cot is null) return ResultadoServicio<bool>.Fail("No se encontro la cotizacion.");

        if (aceptada)
        {
            if (jefeProyectoId <= 0) return ResultadoServicio<bool>.Fail("Debe seleccionar jefe de proyecto.");
            var result = await AdjudicarYCrearProyectoAsync(tenantId, cotizacionId, jefeProyectoId, usuarioAccion, cancellationToken);
            return result.Success ? ResultadoServicio<bool>.Ok(true) : ResultadoServicio<bool>.Fail(result.Error ?? "No se pudo adjudicar.");
        }

        var rows = await _repo.CambiarEstadoAsync(tenantId, cotizacionId, "Perdida", usuarioAccion, cancellationToken);
        return rows > 0 ? ResultadoServicio<bool>.Ok(true) : ResultadoServicio<bool>.Fail("No se pudo registrar el rechazo.");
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
                if (result.Success) _session.Commit();
                else _session.Rollback();
            }

            return result;
        }
        catch
        {
            if (started) _session.Rollback();
            throw;
        }
    }

    private static string? TrimOrNull(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}

internal static class CotizacionSaveRowExtensions
{
    public static CotizacionSaveRow WithTrim(this CotizacionSaveRow row) => new()
    {
        IdCotizacion = row.IdCotizacion,
        TenantId = row.TenantId,
        UsuarioAccion = row.UsuarioAccion,
        Titulo = row.Titulo.Trim(),
        Descripcion = TrimOrNull(row.Descripcion),
        FechaEmision = row.FechaEmision.Date,
        ValidezDias = row.ValidezDias,
        PlazoEjecucionDiasHabiles = row.PlazoEjecucionDiasHabiles,
        FechaEstimadaInicio = row.FechaEstimadaInicio?.Date,
        FechaEstimadaEntrega = row.FechaEstimadaEntrega?.Date,
        FormaPagoId = row.FormaPagoId is > 0 ? row.FormaPagoId : null,
        FormaPago = TrimOrNull(row.FormaPago),
        CondicionesComerciales = TrimOrNull(row.CondicionesComerciales),
        NotasInternas = TrimOrNull(row.NotasInternas),
        NotasCliente = TrimOrNull(row.NotasCliente),
        EsExentoIVA = row.EsExentoIVA,
        TasaIVA = row.TasaIVA
    };

    private static string? TrimOrNull(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}
