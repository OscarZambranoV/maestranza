using Maestranza.BL.Modelos.Catalogo;
using Maestranza.DAL.Repositorios;

namespace Maestranza.BL.Servicios;

public sealed class ProductoServicio : IProductoServicio
{
    private readonly IProductoRepositorio _repositorio;

    public ProductoServicio(IProductoRepositorio repositorio) =>
        _repositorio = repositorio;

    public async Task<IReadOnlyList<ProductoListado>> ObtenerCatalogoAsync(CancellationToken cancellationToken = default)
    {
        var entidades = await _repositorio.ObtenerTodosAsync(cancellationToken).ConfigureAwait(false);
        return entidades
            .Select(p => new ProductoListado(p.Id, p.Nombre, p.Precio))
            .ToList();
    }
}
