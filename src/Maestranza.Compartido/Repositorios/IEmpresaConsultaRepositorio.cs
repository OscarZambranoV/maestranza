using Maestranza.Compartido.Autenticacion;

namespace Maestranza.Compartido.Repositorios;

public interface IEmpresaConsultaRepositorio
{
    Task<IReadOnlyList<LoginEmpresaDto>> ListarActivasParaSuperAdminAsync();
    Task<EmpresaCabeceraSesionDto?> ObtenerCabeceraSesionAsync(int idEmpresa);
}
