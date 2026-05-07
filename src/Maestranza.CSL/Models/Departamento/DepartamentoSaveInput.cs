using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Departamento;

public sealed class DepartamentoSaveInput
{
    public long IdDepartamento { get; set; }

    [StringLength(40)]
    public string Codigo { get; set; } = string.Empty;

    [Required]
    [StringLength(140)]
    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public long? JefeDepartamentoId { get; set; }
}
