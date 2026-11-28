using Microsoft.Extensions.Options;
using TallerAutomotriz.Negocio.Interfaces;

namespace TallerAutomotriz.Infraestructura.Email;

/// <summary>
/// Despachador de correo real que selecciona el canal configurado (API HTTPS Resend/Brevo o SMTP con MailKit).
/// </summary>
public class ConfigurableEmailService : IEmailService
{
    private readonly EmailApiSettings _apiSettings;
    private readonly SmtpEmailService _smtpService;
    private readonly HttpApiEmailSender _httpApiSender;

    public ConfigurableEmailService(
        IOptions<EmailApiSettings> apiSettings,
        SmtpEmailService smtpService,
        HttpApiEmailSender httpApiSender)
    {
        _apiSettings = apiSettings.Value;
        _smtpService = smtpService;
        _httpApiSender = httpApiSender;
    }

    public Task SendPasswordResetEmailAsync(
        string toEmail,
        string nombreCompleto,
        string resetUrl,
        int expirationMinutes,
        CancellationToken cancellationToken = default)
    {
        var provider = ResolveProvider();

        return provider switch
        {
            "resend" => _httpApiSender.SendViaResendAsync(toEmail, nombreCompleto, resetUrl, expirationMinutes, cancellationToken),
            "brevo" => _httpApiSender.SendViaBrevoAsync(toEmail, nombreCompleto, resetUrl, expirationMinutes, cancellationToken),
            _ => _smtpService.SendPasswordResetEmailAsync(toEmail, nombreCompleto, resetUrl, expirationMinutes, cancellationToken)
        };
    }

    private string ResolveProvider()
    {
        if (!string.IsNullOrWhiteSpace(_apiSettings.Provider))
        {
            return _apiSettings.Provider.Trim().ToLowerInvariant();
        }

        var apiKey = _apiSettings.ApiKey.Trim();
        if (apiKey.StartsWith("re_", StringComparison.OrdinalIgnoreCase))
        {
            return "resend";
        }

        if (apiKey.StartsWith("xkeysib-", StringComparison.OrdinalIgnoreCase))
        {
            return "brevo";
        }

        return "smtp";
    }
}
