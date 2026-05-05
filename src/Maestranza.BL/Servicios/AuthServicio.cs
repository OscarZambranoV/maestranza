using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Text;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.BL.Correo;
using Maestranza.Compartido.Autenticacion;
using BCrypt.Net;
using Microsoft.Extensions.Options;

namespace Maestranza.BL.Servicios;

public sealed class AuthServicio : IAuthServicio
{
    private readonly IAuthRepositorio _authRepository;
    private readonly IPasswordRecoveryRepositorio _passwordRecoveryRepository;
    private readonly IEmailSender _emailSender;
    private readonly PasswordRecoverySettings _passwordRecoverySettings;

    public AuthServicio(
        IAuthRepositorio authRepository,
        IPasswordRecoveryRepositorio passwordRecoveryRepository,
        IEmailSender emailSender,
        IOptions<PasswordRecoverySettings> passwordRecoverySettings)
    {
        _authRepository = authRepository;
        _passwordRecoveryRepository = passwordRecoveryRepository;
        _emailSender = emailSender;
        _passwordRecoverySettings = passwordRecoverySettings.Value;
    }

    public async Task<ResultadoServicio<LoginResultDto>> AutenticarAsync(LoginRequest request)
    {
        request.Email = (request.Email ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return ResultadoServicio<LoginResultDto>.Fail("El email es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return ResultadoServicio<LoginResultDto>.Fail("La contraseña es obligatoria.");
        }

        if (!IsEmailValid(request.Email))
        {
            return ResultadoServicio<LoginResultDto>.Fail("El email no tiene un formato valido.");
        }

        var auth = await _authRepository.LoginAutenticarAsync(request.Email);
        if (auth is null)
        {
            await _authRepository.RegistrarLogAccesoAsync(null, null, request.Email, "LOGIN_FAIL", "usuario_no_existe", request.IpAddress, request.UserAgent);
            return ResultadoServicio<LoginResultDto>.Fail("Usuario o contraseña incorrectos.");
        }

        var passwordValida = false;
        try
        {
            passwordValida = BCrypt.Net.BCrypt.Verify(request.Password, auth.PasswordHash);
        }
        catch (SaltParseException)
        {
            await _authRepository.RegistrarLogAccesoAsync(
                auth.IdUsuario,
                null,
                request.Email,
                "LOGIN_FAIL",
                "password_hash_invalido",
                request.IpAddress,
                request.UserAgent);

            return ResultadoServicio<LoginResultDto>.Fail("No se pudo validar la contrasena del usuario. Contacta al super administrador.");
        }

        if (!passwordValida)
        {
            await _authRepository.RegistrarLogAccesoAsync(auth.IdUsuario, null, request.Email, "LOGIN_FAIL", "password_incorrecta", request.IpAddress, request.UserAgent);
            return ResultadoServicio<LoginResultDto>.Fail("Usuario o contraseña incorrectos.");
        }

        var empresas = await _authRepository.LoginEmpresasAsync(auth.IdUsuario);

        if (auth.EsSuperAdmin != 1 && (empresas is null || empresas.Count == 0))
        {
            await _authRepository.RegistrarLogAccesoAsync(
                auth.IdUsuario,
                null,
                request.Email,
                "LOGIN_FAIL",
                "sin_empresas_activos",
                request.IpAddress,
                request.UserAgent);

            return ResultadoServicio<LoginResultDto>.Fail("Tu usuario no tiene empresas activos asignados. Contacta al super administrador.");
        }

        if (auth.EsSuperAdmin != 1 && empresas.All(c => c.PuedeOperar != 1))
        {
            await _authRepository.RegistrarLogAccesoAsync(
                auth.IdUsuario,
                null,
                request.Email,
                "LOGIN_FAIL",
                "empresas_suspendidos_o_vencidos",
                request.IpAddress,
                request.UserAgent);

            var primerBloqueo = empresas.FirstOrDefault(c => !string.IsNullOrWhiteSpace(c.MotivoBloqueo))?.MotivoBloqueo;
            return ResultadoServicio<LoginResultDto>.Fail(primerBloqueo ?? "Tus empresas asignados no tienen acceso operativo. Contacta al super administrador.");
        }

        var result = new LoginResultDto
        {
            IdUsuario = auth.IdUsuario,
            NombreCompleto = auth.NombreCompleto,
            Email = auth.Email,
            DebeCambiarPassword = auth.DebeCambiarPassword,
            EsSuperAdmin = auth.EsSuperAdmin,
            Empresas = empresas
        };

        await _authRepository.RegistrarLogAccesoAsync(auth.IdUsuario, null, request.Email, "LOGIN_OK", null, request.IpAddress, request.UserAgent);

        return ResultadoServicio<LoginResultDto>.Ok(result);
    }

    public Task<IReadOnlyList<LoginMenuDto>> ObtenerMenuAsync(int idUsuario, int idEmpresa, bool esSuperAdmin)
    {
        return _authRepository.LoginMenuAsync(idUsuario, idEmpresa, esSuperAdmin);
    }

    public Task<string?> ObtenerAlcanceDatosModuloAsync(int idUsuario, int idEmpresa, bool esSuperAdmin, string codigoModulo)
    {
        return _authRepository.ObtenerAlcanceDatosModuloAsync(idUsuario, idEmpresa, esSuperAdmin, codigoModulo);
    }

    public Task<bool> TieneAccesoModuloAsync(int idUsuario, int idEmpresa, string codigoModulo, bool esSuperAdmin)
    {
        return _authRepository.TieneAccesoModuloAsync(idUsuario, idEmpresa, codigoModulo, esSuperAdmin);
    }

    public Task<IReadOnlyList<LoginEmpresaDto>> ObtenerEmpresasAsync(int idUsuario)
    {
        return _authRepository.LoginEmpresasAsync(idUsuario);
    }

    public Task<EmpresaAccessStatusDto?> ObtenerAccesoEmpresaAsync(int idUsuario, int idEmpresa, bool esSuperAdmin)
    {
        return _authRepository.ObtenerAccesoEmpresaAsync(idUsuario, idEmpresa, esSuperAdmin);
    }

    public Task<AuthSessionStatusDto?> ObtenerEstadoSesionAsync(int idUsuario)
    {
        return _authRepository.ObtenerEstadoSesionAsync(idUsuario);
    }

    public Task RegistrarLogoutAsync(int idUsuario, int? idEmpresa, string email, string? ipAddress, string? userAgent)
    {
        return _authRepository.RegistrarLogAccesoAsync(idUsuario, idEmpresa, email, "LOGOUT", null, ipAddress, userAgent);
    }

    public async Task<ResultadoServicio<bool>> SolicitarRecuperacionPasswordAsync(PasswordRecoveryRequest request)
    {
        request.Email = (request.Email ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(request.Email) || !IsEmailValid(request.Email))
        {
            return ResultadoServicio<bool>.Ok(true);
        }

        var usuario = await _passwordRecoveryRepository.BuscarUsuarioParaRecuperacionAsync(request.Email);
        if (usuario is null || usuario.ActivoUsuario != 1 || usuario.TieneEmpresasActivos != 1)
        {
            return ResultadoServicio<bool>.Ok(true);
        }

        var tokenPlano = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');

        var tokenHash = HashToken(tokenPlano);
        var minutosExpiracion = _passwordRecoverySettings.TokenExpirationMinutes <= 0
            ? 30
            : _passwordRecoverySettings.TokenExpirationMinutes;
        var fechaExpiracion = DateTime.UtcNow.AddMinutes(minutosExpiracion);

        await _passwordRecoveryRepository.InvalidarTokensPendientesAsync(usuario.IdUsuario);
        await _passwordRecoveryRepository.CrearTokenRecuperacionAsync(
            usuario.IdUsuario,
            tokenHash,
            fechaExpiracion,
            request.IpAddress,
            request.UserAgent);

        var urlBase = string.IsNullOrWhiteSpace(request.BaseUrl)
            ? string.Empty
            : request.BaseUrl.TrimEnd('/');
        var resetUrl = $"{urlBase}/Auth/Restablecer?token={Uri.EscapeDataString(tokenPlano)}";

        var asunto = "Recuperacion de contrasena - Maestranza";
        var html = BuildRecoveryEmailHtml(new PasswordRecoveryEmailModel
        {
            UserEmail = usuario.Email,
            ResetUrl = resetUrl,
            ExpirationMinutes = minutosExpiracion
        });
        var texto = $"Recuperacion de contrasena. Usa este enlace: {resetUrl}. Expira en {minutosExpiracion} minutos.";

        await _emailSender.SendAsync(usuario.Email, asunto, html, texto);

        return ResultadoServicio<bool>.Ok(true);
    }

    public async Task<ResultadoServicio<bool>> RestablecerPasswordAsync(PasswordResetRequest request)
    {
        request.Token = (request.Token ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(request.Token))
        {
            return ResultadoServicio<bool>.Fail("Token invalido.");
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return ResultadoServicio<bool>.Fail("La contrasena es obligatoria.");
        }

        if (request.Password.Length > 255)
        {
            return ResultadoServicio<bool>.Fail("La contrasena no puede superar 255 caracteres.");
        }

        var tokenHash = HashToken(request.Token);
        var token = await _passwordRecoveryRepository.ObtenerTokenValidoAsync(tokenHash);

        if (token is null || token.Usado == 1 || token.ActivoUsuario != 1 || token.FechaExpiracion <= DateTime.UtcNow)
        {
            return ResultadoServicio<bool>.Fail("El enlace de recuperacion es invalido o expiro.");
        }

        var hash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        var rows = await _passwordRecoveryRepository.RestablecerPasswordAsync(
            token.IdUsuario,
            hash,
            token.IdPasswordRecoveryToken,
            request.IpAddress,
            request.UserAgent);

        if (rows <= 0)
        {
            return ResultadoServicio<bool>.Fail("No se pudo restablecer la contrasena.");
        }

        return ResultadoServicio<bool>.Ok(true);
    }

    private static bool IsEmailValid(string email)
    {
        return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
    }

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static string BuildRecoveryEmailHtml(PasswordRecoveryEmailModel model)
    {
        return $@"
<div style='font-family: Arial, sans-serif; color:#1f2937;'>
  <h2 style='margin:0 0 12px;'>Recuperacion de contrasena</h2>
  <p style='margin:0 0 10px;'>Recibimos una solicitud para restablecer la contrasena de <strong>{System.Net.WebUtility.HtmlEncode(model.UserEmail)}</strong>.</p>
  <p style='margin:0 0 14px;'>Este enlace expira en <strong>{model.ExpirationMinutes} minutos</strong>.</p>
  <p style='margin:0 0 18px;'>
    <a href='{System.Net.WebUtility.HtmlEncode(model.ResetUrl)}' style='background:#2c5282;color:#fff;padding:10px 14px;border-radius:6px;text-decoration:none;display:inline-block;'>Restablecer contrasena</a>
  </p>
  <p style='margin:0;color:#6b7280;font-size:12px;'>Si no solicitaste este cambio, ignora este correo.</p>
</div>";
    }
}


