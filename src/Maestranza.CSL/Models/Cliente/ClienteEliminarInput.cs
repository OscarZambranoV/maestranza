using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Cliente;

public sealed class ClienteEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdCliente { get; set; }
}
