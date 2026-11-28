using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using TallerAutomotriz.Negocio.Interfaces;

namespace TallerAutomotriz.Infraestructura.Email;

/// <summary>
/// Implementación real de IEmailService usando MailKit sobre SMTP con STARTTLS/SSL.
/// </summary>
public class SmtpEmailService : IEmailService
{
    private readonly SmtpSettings _settings;
    private readonly ILogger<SmtpEmailService> _logger;

    public SmtpEmailService(IOptions<SmtpSettings> settings, ILogger<SmtpEmailService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendPasswordResetEmailAsync(
        string toEmail,
        string nombreCompleto,
        string resetUrl,
        int expirationMinutes,
        CancellationToken cancellationToken = default)
    {
        ValidateConfiguration();

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
        message.To.Add(new MailboxAddress(nombreCompleto, toEmail));
        message.Subject = PasswordResetEmailTemplate.Subject;

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = PasswordResetEmailTemplate.BuildHtmlBody(nombreCompleto, resetUrl, expirationMinutes),
            TextBody = PasswordResetEmailTemplate.BuildTextBody(nombreCompleto, resetUrl, expirationMinutes)
        };

        message.Body = bodyBuilder.ToMessageBody();

        using var smtp = new SmtpClient();
        var secureOption = _settings.UseSsl
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;

        _logger.LogInformation("Conectando al servidor SMTP {Host}:{Port} para envío de recuperación.", _settings.Host, _settings.Port);

        await smtp.ConnectAsync(_settings.Host, _settings.Port, secureOption, cancellationToken);
        await smtp.AuthenticateAsync(_settings.Username, _settings.Password, cancellationToken);
        await smtp.SendAsync(message, cancellationToken);
        await smtp.DisconnectAsync(true, cancellationToken);

        _logger.LogInformation("Correo de recuperación enviado correctamente a través de SMTP.");
    }

    private void ValidateConfiguration()
    {
        if (string.IsNullOrWhiteSpace(_settings.Host) ||
            string.IsNullOrWhiteSpace(_settings.Username) ||
            string.IsNullOrWhiteSpace(_settings.Password) ||
            string.IsNullOrWhiteSpace(_settings.SenderEmail))
        {
            throw new InvalidOperationException(
                "El servicio SMTP no está configurado. Define SmtpSettings (Host, Port, Username, Password, SenderEmail) mediante User Secrets o variables de entorno.");
        }
    }
}
