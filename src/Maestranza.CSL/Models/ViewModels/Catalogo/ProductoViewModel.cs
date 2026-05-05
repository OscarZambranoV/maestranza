namespace Maestranza.CSL.Models.ViewModels.Catalogo;

public sealed class ProductoViewModel
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public decimal Precio { get; set; }
}
