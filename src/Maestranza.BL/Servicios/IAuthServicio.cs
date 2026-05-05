using Maestranza.Compartido.Autenticacion;
using Maestranza.Compartido.Comun;

namespace Maestranza.BL.Servicios;

public interface IAuthServicio
{
    Task<ResultadoServicio<LoginResultDto>> AutenticarAsync(LoginRequest request);
    Task<IReadOnlyList<LoginMenuDto>> ObtenerMenuAsync(int idUsuario, int idEmpresa, bool esSuperAdmin);
    Task<string?> ObtenerAlcanceDatosModuloAsync(int idUsuario, int idEmpresa, bool esSuperAdmin, string codigoModulo);
    Task<bool> TieneAccesoModuloAsync(int idUsuario, int idEmpresa, string codigoModulo, bool esSuperAdmin);
    Task<IReadOnlyList<LoginEmpresaDto>> ObtenerEmpresasAsync(int idUsuario);
    Task<EmpresaAccessStatusDto?> ObtenerAccesoEmpresaAsync(int idUsuario, int idEmpresa, bool esSuperAdmin);
    Task<AuthSessionStatusDto?> ObtenerEstadoSesionAsync(int idUsuario);
    Task RegistrarLogoutAsync(int idUsuario, int? idEmpresa, string email, string? ipAddress, string? userAgent);
    Task<ResultadoServicio<bool>> SolicitarRecuperacionPasswordAsync(PasswordRecoveryRequest request);
    Task<ResultadoServicio<bool>> RestablecerPasswordAsync(PasswordResetRequest request);
}
