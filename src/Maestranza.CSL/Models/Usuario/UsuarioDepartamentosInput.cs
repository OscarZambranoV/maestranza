using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Usuario;

public sealed class UsuarioDepartamentosInput
{
    [Range(1, long.MaxValue)]
    public long IdUsuario { get; set; }

    public List<UsuarioDepartamentoItemInput> Departamentos { get; set; } = new();
}

public sealed class UsuarioDepartamentoItemInput
{
    [Range(1, long.MaxValue)]
    public long DepartamentoId { get; set; }

    [Range(0, 1)]
    public int bEsPrincipal { get; set; }
}
