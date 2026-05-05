using Maestranza.Compartido.Autenticacion;

namespace Maestranza.Compartido.Repositorios;

public interface IPasswordRecoveryRepositorio
{
    Task<PasswordRecoveryTokenDto?> BuscarUsuarioParaRecuperacionAsync(string email);
    Task<int> CrearTokenRecuperacionAsync(int idUsuario, string tokenHash, DateTime fechaExpiracion, string? ipAddress, string? userAgent);
    Task InvalidarTokensPendientesAsync(int idUsuario);
    Task<PasswordRecoveryTokenValidationDto?> ObtenerTokenValidoAsync(string tokenHash);
    Task<int> RestablecerPasswordAsync(int idUsuario, string passwordHash, int idPasswordRecoveryToken, string? ipAddress, string? userAgent);
}
