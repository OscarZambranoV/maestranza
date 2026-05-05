using Maestranza.CSL.Models.ViewModels.Catalogo;

namespace Maestranza.CSL.Models.ViewModels;

public sealed class InicioViewModel
{
    public IList<ProductoViewModel> Productos { get; set; } = [];
}
