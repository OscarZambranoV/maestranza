using Maestranza.Compartido.Autenticacion;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.BL.Servicios;

public interface IEmpresaSesionServicio
{
    Task<IReadOnlyList<LoginEmpresaDto>> ListarParaSuperAdministradorAsync();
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

    public Task<EmpresaCabeceraSesionDto?> ObtenerCabeceraAsync(int idEmpresa) =>
        _repositorio.ObtenerCabeceraSesionAsync(idEmpresa);
}
