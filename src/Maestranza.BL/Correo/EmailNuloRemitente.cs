using Microsoft.Extensions.Logging;

namespace Maestranza.BL.Correo;

public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string htmlBody, string? textBody = null);
}

public sealed class EmailNuloRemitente : IEmailSender
{
    private readonly ILogger<EmailNuloRemitente> _logger;

    public EmailNuloRemitente(ILogger<EmailNuloRemitente> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string toEmail, string subject, string htmlBody, string? textBody = null)
    {
        _logger.LogWarning("SMTP no configurado: se omitió envío de correo a {Email}, asunto: {Subject}", toEmail, subject);
        return Task.CompletedTask;
    }
}
