using Maestranza.Compartido.Autenticacion;

namespace Maestranza.Compartido.Repositorios;

public interface IAuthRepositorio
{
    Task<LoginAuthDto?> LoginAutenticarAsync(string email);
    Task<IReadOnlyList<LoginEmpresaDto>> LoginEmpresasAsync(int idUsuario);
    Task<EmpresaAccessStatusDto?> ObtenerAccesoEmpresaAsync(int idUsuario, int idEmpresa, bool esSuperAdmin);
    Task<IReadOnlyList<LoginMenuDto>> LoginMenuAsync(int idUsuario, int idEmpresa, bool esSuperAdmin);
    Task<string?> ObtenerAlcanceDatosModuloAsync(int idUsuario, int idEmpresa, bool esSuperAdmin, string codigoModulo);
    Task<bool> TieneAccesoModuloAsync(int idUsuario, int idEmpresa, string codigoModulo, bool esSuperAdmin);
    Task<AuthSessionStatusDto?> ObtenerEstadoSesionAsync(int idUsuario);
    Task RegistrarLogAccesoAsync(int? idUsuario, int? idEmpresa, string emailIntento, string tipo, string? motivoFallo, string? ipAddress, string? userAgent);
    Task<int> CerrarSesionesActivasAsync(int idUsuario);
}
