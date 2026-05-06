using Maestranza.Compartido.Autenticacion;
using Maestranza.Compartido.EmpresaAdmin;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.BL.Servicios;

public interface IEmpresaSesionServicio
{
    Task<IReadOnlyList<LoginEmpresaDto>> ListarParaSuperAdministradorAsync();
    Task<IReadOnlyList<EmpresaPanelListDto>> ListarPanelSuperAdministradorAsync();
    Task<IReadOnlyList<EmpresaAdministradorUsuarioDto>> ListarAdministradoresTenantAsync();
    Task<EmpresaCabeceraSesionDto?> ObtenerCabeceraAsync(int idEmpresa);
}

public sealed class EmpresaSesionServicio : IEmpresaSesionServicio
{
    private readonly IEmpresaConsultaRepositorio _repositorio;

    public EmpresaSesionServicio(IEmpresaConsultaRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    public Task<IReadOnlyList<LoginEmpresaDto>> ListarParaSuperAdministradorAsync() =>
        _repositorio.ListarActivasParaSuperAdminAsync();

    public Task<IReadOnlyList<EmpresaPanelListDto>> ListarPanelSuperAdministradorAsync() =>
        _repositorio.ListarPanelSuperAdminAsync();

    public Task<IReadOnlyList<EmpresaAdministradorUsuarioDto>> ListarAdministradoresTenantAsync() =>
        _repositorio.ListarAdministradoresTenantAsync();

    public Task<EmpresaCabeceraSesionDto?> ObtenerCabeceraAsync(int idEmpresa) =>
        _repositorio.ObtenerCabeceraSesionAsync(idEmpresa);
}
