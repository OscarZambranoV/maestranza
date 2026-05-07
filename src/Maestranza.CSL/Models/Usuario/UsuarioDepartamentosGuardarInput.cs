using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Usuario;

public sealed class UsuarioDepartamentosGuardarInput
{
    [Range(1, long.MaxValue)]
    public long IdUsuario { get; set; }

    public List<UsuarioDepartamentoInput> Departamentos { get; set; } = new();
}

public sealed class UsuarioDepartamentoInput
{
    [Range(1, long.MaxValue)]
    public long IdDepartamento { get; set; }

    [Range(0, 1)]
    public int EsPrincipal { get; set; }
}
