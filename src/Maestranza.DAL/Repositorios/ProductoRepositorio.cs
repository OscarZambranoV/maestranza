using Maestranza.DAL.Entidades;

namespace Maestranza.DAL.Repositorios;

public sealed class ProductoRepositorio : IProductoRepositorio
{
    private static readonly IReadOnlyList<Producto> Semilla =
    [
        new Producto { Id = 1, Nombre = "Tuerca M8", Precio = 0.45m },
        new Producto { Id = 2, Nombre = "Arandela plana", Precio = 0.12m },
        new Producto { Id = 3, Nombre = "Tornillo hexagonal", Precio = 0.89m }
    ];

    public Task<IReadOnlyList<Producto>> ObtenerTodosAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Semilla);
}
