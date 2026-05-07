using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Departamento;

public sealed class DepartamentoEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdDepartamento { get; set; }
}
