using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface ICategoriaManoObraServicio
{
    Task<IReadOnlyList<CategoriaManoObraListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<CategoriaManoObraDetalleDto?> ObtenerAsync(long idCategoriaManoObra, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(CategoriaManoObraGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idCategoriaManoObra, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class CategoriaManoObraGuardarParametros
{
    public long IdCategoriaManoObra { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public string ModoPago { get; init; } = string.Empty;
    public decimal TarifaBase { get; init; }
    public string Moneda { get; init; } = "CLP";
}

public sealed class CategoriaManoObraServicio : ICategoriaManoObraServicio
{
    private static readonly string[] ModosPagoValidos = { "Hora", "Faena", "Mensual", "Mixto" };

    private readonly ICategoriaManoObraRepositorio _repo;
    private readonly IDbSession _session;

    public CategoriaManoObraServicio(ICategoriaManoObraRepositorio repo, IDbSession session)
    {
        _repo = repo;
        _session = session;
    }

    public Task<IReadOnlyList<CategoriaManoObraListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repo.ListarPorTenantAsync(tenantId, cancellationToken);

    public Task<CategoriaManoObraDetalleDto?> ObtenerAsync(long idCategoriaManoObra, long tenantId, CancellationToken cancellationToken = default) =>
        idCategoriaManoObra <= 0
            ? Task.FromResult<CategoriaManoObraDetalleDto?>(null)
            : _repo.ObtenerPorTenantAsync(idCategoriaManoObra, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(CategoriaManoObraGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var nombre = (p.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0)
            return ResultadoServicio<long>.Fail("El nombre es obligatorio.");
        if (nombre.Length > 160)
            return ResultadoServicio<long>.Fail("El nombre supera los 160 caracteres.");

        var codigo = string.IsNullOrWhiteSpace(p.Codigo) ? null : p.Codigo.Trim().ToUpperInvariant();
        if (codigo is { Length: > 60 })
            return ResultadoServicio<long>.Fail("El codigo supera los 60 caracteres.");

        var modoPago = (p.ModoPago ?? string.Empty).Trim();
        if (!ModosPagoValidos.Contains(modoPago))
            return ResultadoServicio<long>.Fail("El modo de pago seleccionado no es valido.");

        if (p.TarifaBase < 0)
            return ResultadoServicio<long>.Fail("La tarifa base no puede ser negativa.");

        var moneda = string.IsNullOrWhiteSpace(p.Moneda) ? "CLP" : p.Moneda.Trim().ToUpperInvariant();
        if (moneda.Length > 10)
            return ResultadoServicio<long>.Fail("La moneda supera los 10 caracteres.");

        long? excluirId = p.IdCategoriaManoObra <= 0 ? null : p.IdCategoriaManoObra;
        if (await _repo.ExisteNombreOtroAsync(p.TenantId, nombre.ToLowerInvariant(), excluirId, cancellationToken))
            return ResultadoServicio<long>.Fail("Ya existe una categoria de mano de obra con ese nombre.");

        if (!string.IsNullOrWhiteSpace(codigo) && await _repo.ExisteCodigoOtroAsync(p.TenantId, codigo.ToLowerInvariant(), excluirId, cancellationToken))
            return ResultadoServicio<long>.Fail("Ya existe una categoria de mano de obra con ese codigo.");

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            if (p.IdCategoriaManoObra <= 0)
            {
                var inserted = await _repo.InsertarAsync(new CategoriaManoObraInsertRow
                {
                    TenantId = p.TenantId,
                    Nombre = nombre,
                    Codigo = codigo,
                    Descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim(),
                    ModoPago = modoPago,
                    TarifaBase = p.TarifaBase,
                    Moneda = moneda,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);

                if (inserted <= 0)
                {
                    if (started) { _session.Rollback(); started = false; }
                    return ResultadoServicio<long>.Fail("No se pudo guardar la categoria.");
                }

                if (started) _session.Commit();
                return ResultadoServicio<long>.Ok(inserted);
            }

            var actualizado = await _repo.ActualizarAsync(new CategoriaManoObraUpdateRow
            {
                Id = p.IdCategoriaManoObra,
                TenantId = p.TenantId,
                Nombre = nombre,
                Codigo = codigo,
                Descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim(),
                ModoPago = modoPago,
                TarifaBase = p.TarifaBase,
                Moneda = moneda,
                UsuarioModificacion = p.UsuarioAccion
            }, cancellationToken);

            if (actualizado <= 0)
            {
                if (started) { _session.Rollback(); started = false; }
                return ResultadoServicio<long>.Fail("No se encontro la categoria o ya no esta disponible.");
            }

            if (started) _session.Commit();
            return ResultadoServicio<long>.Ok(p.IdCategoriaManoObra);
        }
        catch
        {
            if (started) _session.Rollback();
            throw;
        }
    }

    public async Task<ResultadoServicio<bool>> EliminarAsync(long idCategoriaManoObra, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        if (idCategoriaManoObra <= 0)
            return ResultadoServicio<bool>.Fail("Identificador invalido.");

        if (await _repo.TieneUsoAsync(idCategoriaManoObra, tenantId, cancellationToken))
            return ResultadoServicio<bool>.Fail("No se puede eliminar la categoria porque ya tiene uso en cotizaciones, usuarios o recargos.");

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            var filas = await _repo.MarcarInhabilitadoAsync(idCategoriaManoObra, tenantId, usuarioAccion, cancellationToken);
            if (filas <= 0)
            {
                if (started) { _session.Rollback(); started = false; }
                return ResultadoServicio<bool>.Fail("No se encontro la categoria o no pertenece a esta empresa.");
            }

            if (started) _session.Commit();
            return ResultadoServicio<bool>.Ok(true);
        }
        catch
        {
            if (started) _session.Rollback();
            throw;
        }
    }
}
