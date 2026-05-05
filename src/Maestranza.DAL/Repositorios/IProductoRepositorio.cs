using Maestranza.DAL.Entidades;

namespace Maestranza.DAL.Repositorios;

public interface IProductoRepositorio
{
    Task<IReadOnlyList<Producto>> ObtenerTodosAsync(CancellationToken cancellationToken = default);
}
