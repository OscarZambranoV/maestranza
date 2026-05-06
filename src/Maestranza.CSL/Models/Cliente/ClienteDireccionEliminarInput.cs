using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Cliente;

public sealed class ClienteDireccionEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdDireccion { get; set; }

    [Range(1, long.MaxValue)]
    public long IdCliente { get; set; }
}
