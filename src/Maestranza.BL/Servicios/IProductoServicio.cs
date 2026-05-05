using Maestranza.BL.Modelos.Catalogo;

namespace Maestranza.BL.Servicios;

public interface IProductoServicio
{
    Task<IReadOnlyList<ProductoListado>> ObtenerCatalogoAsync(CancellationToken cancellationToken = default);
}
