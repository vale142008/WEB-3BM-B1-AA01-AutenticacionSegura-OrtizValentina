namespace TallerAutomotriz.Infraestructura.Email;

/// <summary>
/// Configuración para envío de correos reales vía API HTTPS (Resend o Brevo) cuando los puertos SMTP están bloqueados.
/// </summary>
public class EmailApiSettings
{
    public const string SectionName = "EmailApiSettings";

    /// <summary>
    /// Proveedor activo: "Smtp", "Resend" o "Brevo". Si se omite, se deduce según ApiKey o usa SMTP.
    /// </summary>
    public string Provider { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderName { get; set; } = "Taller Automotriz - Soporte de Acceso";
}
