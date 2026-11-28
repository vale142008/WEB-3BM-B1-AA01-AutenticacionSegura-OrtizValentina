using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TallerAutomotriz.Infraestructura.Email;

/// <summary>
/// Envío real de correos mediante API HTTPS (Resend o Brevo) sobre puerto 443.
/// </summary>
public class HttpApiEmailSender
{
    private readonly HttpClient _httpClient;
    private readonly EmailApiSettings _settings;
    private readonly ILogger<HttpApiEmailSender> _logger;

    public HttpApiEmailSender(
        HttpClient httpClient,
        IOptions<EmailApiSettings> settings,
        ILogger<HttpApiEmailSender> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendViaResendAsync(
        string toEmail,
        string nombreCompleto,
        string resetUrl,
        int expirationMinutes,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            throw new InvalidOperationException("Falta configurar EmailApiSettings:ApiKey para Resend en User Secrets.");
        }

        var senderEmail = string.IsNullOrWhiteSpace(_settings.SenderEmail)
            ? "onboarding@resend.dev"
            : _settings.SenderEmail.Trim();

        var fromHeader = $"{_settings.SenderName} <{senderEmail}>";

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey.Trim());
        request.Content = JsonContent.Create(new
        {
            from = fromHeader,
            to = new[] { toEmail },
            subject = PasswordResetEmailTemplate.Subject,
            html = PasswordResetEmailTemplate.BuildHtmlBody(nombreCompleto, resetUrl, expirationMinutes),
            text = PasswordResetEmailTemplate.BuildTextBody(nombreCompleto, resetUrl, expirationMinutes)
        });

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Error al enviar correo vía Resend API ({StatusCode}): {Body}", response.StatusCode, body);
            throw new InvalidOperationException($"Resend API rechazó el envío ({(int)response.StatusCode}).");
        }

        _logger.LogInformation("Correo de recuperación enviado correctamente vía Resend API (HTTPS).");
    }

    public async Task SendViaBrevoAsync(
        string toEmail,
        string nombreCompleto,
        string resetUrl,
        int expirationMinutes,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey) || string.IsNullOrWhiteSpace(_settings.SenderEmail))
        {
            throw new InvalidOperationException(
                "Falta configurar EmailApiSettings:ApiKey y EmailApiSettings:SenderEmail para Brevo en User Secrets.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        request.Headers.Add("api-key", _settings.ApiKey.Trim());
        request.Content = JsonContent.Create(new
        {
            sender = new { name = _settings.SenderName, email = _settings.SenderEmail.Trim() },
            to = new[] { new { email = toEmail, name = nombreCompleto } },
            subject = PasswordResetEmailTemplate.Subject,
            htmlContent = PasswordResetEmailTemplate.BuildHtmlBody(nombreCompleto, resetUrl, expirationMinutes),
            textContent = PasswordResetEmailTemplate.BuildTextBody(nombreCompleto, resetUrl, expirationMinutes)
        });

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Error al enviar correo vía Brevo API ({StatusCode}): {Body}", response.StatusCode, body);
            throw new InvalidOperationException($"Brevo API rechazó el envío ({(int)response.StatusCode}).");
        }

        _logger.LogInformation("Correo de recuperación enviado correctamente vía Brevo API (HTTPS).");
    }
}
