using Maestranza.Compartido.Autenticacion;
using Maestranza.Compartido.EmpresaAdmin;

namespace Maestranza.Compartido.Repositorios;

public interface IEmpresaConsultaRepositorio
{
    Task<IReadOnlyList<LoginEmpresaDto>> ListarActivasParaSuperAdminAsync();
    Task<IReadOnlyList<EmpresaPanelListDto>> ListarPanelSuperAdminAsync();
    Task<IReadOnlyList<EmpresaAdministradorUsuarioDto>> ListarAdministradoresTenantAsync();
    Task<EmpresaCabeceraSesionDto?> ObtenerCabeceraSesionAsync(int idEmpresa);
}
