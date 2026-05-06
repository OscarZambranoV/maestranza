using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.EstadoOportunidad;

public sealed class EstadoOportunidadEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdEstado { get; set; }
}
