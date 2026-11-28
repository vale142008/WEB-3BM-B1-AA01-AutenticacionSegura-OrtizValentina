namespace TallerAutomotriz.Negocio.Options;

/// <summary>
/// Parámetros de configuración de seguridad para sesiones, tokens y bloqueo por intentos fallidos.
/// </summary>
public class AuthSecurityOptions
{
    public const string SectionName = "AuthSecurity";

    public int PasswordResetTokenLifespanMinutes { get; set; } = 30;
    public int SessionTimeoutMinutes { get; set; } = 30;
    public int RememberMeDays { get; set; } = 7;
    public int MaxFailedAccessAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
}
