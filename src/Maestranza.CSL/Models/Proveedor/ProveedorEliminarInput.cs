using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Proveedor;

public sealed class ProveedorEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdProveedor { get; set; }
}
