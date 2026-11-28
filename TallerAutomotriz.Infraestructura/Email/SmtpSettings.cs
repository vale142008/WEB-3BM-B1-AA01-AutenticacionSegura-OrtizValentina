namespace TallerAutomotriz.Infraestructura.Email;

/// <summary>
/// Configuración SMTP leída desde configuración segura (User Secrets o variables de entorno).
/// </summary>
public class SmtpSettings
{
    public const string SectionName = "SmtpSettings";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool UseSsl { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderName { get; set; } = "Taller Automotriz - Soporte de Acceso";
}
