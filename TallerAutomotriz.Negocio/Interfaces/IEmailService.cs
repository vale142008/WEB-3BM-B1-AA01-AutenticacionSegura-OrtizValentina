namespace TallerAutomotriz.Negocio.Interfaces;

/// <summary>
/// Contrato de infraestructura para envío real de correos electrónicos.
/// </summary>
public interface IEmailService
{
    Task SendPasswordResetEmailAsync(
        string toEmail,
        string nombreCompleto,
        string resetUrl,
        int expirationMinutes,
        CancellationToken cancellationToken = default);
}
