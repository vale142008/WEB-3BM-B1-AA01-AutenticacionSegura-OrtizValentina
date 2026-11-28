using System.Net;

namespace TallerAutomotriz.Infraestructura.Email;

/// <summary>
/// Plantilla compartida para correos de recuperación de contraseña (HTML y texto plano).
/// </summary>
internal static class PasswordResetEmailTemplate
{
    public const string Subject = "Recuperación de contraseña - Sistema de Mantenimiento Automotriz";

    public static string BuildHtmlBody(string nombreCompleto, string resetUrl, int expirationMinutes)
    {
        var encodedName = WebUtility.HtmlEncode(nombreCompleto);
        var encodedUrl = WebUtility.HtmlEncode(resetUrl);

        return $"""
            <div style="font-family: 'Segoe UI', Arial, sans-serif; max-width: 600px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 10px; overflow: hidden;">
                <div style="background-color: #1e293b; color: #ffffff; padding: 20px 24px;">
                    <h2 style="margin: 0; font-size: 20px;">Taller Mecánico &amp; Concesionario</h2>
                    <p style="margin: 4px 0 0; font-size: 13px; color: #cbd5e1;">Módulo de Seguridad e Identidad</p>
                </div>
                <div style="padding: 24px; color: #1e293b; line-height: 1.6;">
                    <p>Hola <strong>{encodedName}</strong>,</p>
                    <p>Recibimos una solicitud para restablecer la contraseña de tu cuenta.</p>
                    <p>Haz clic en el siguiente botón para establecer una nueva contraseña. Este enlace tiene una vigencia de <strong>{expirationMinutes} minutos</strong> y solo puede utilizarse una vez:</p>
                    <p style="margin: 26px 0; text-align: center;">
                        <a href="{encodedUrl}" style="background-color: #ea580c; color: #ffffff; padding: 12px 24px; text-decoration: none; border-radius: 6px; font-weight: 600; display: inline-block;">
                            Restablecer contraseña
                        </a>
                    </p>
                    <p style="font-size: 13px; color: #475569;">Si el botón no funciona, copia y pega este enlace en tu navegador:</p>
                    <p style="font-size: 12px; word-break: break-all; background: #f8fafc; padding: 10px; border-radius: 6px; border: 1px solid #e2e8f0;">{encodedUrl}</p>
                    <p style="font-size: 13px; color: #64748b; margin-top: 20px;">Si no solicitaste este cambio, puedes ignorar este mensaje. Tu contraseña actual seguirá intacta.</p>
                </div>
            </div>
            """;
    }

    public static string BuildTextBody(string nombreCompleto, string resetUrl, int expirationMinutes)
    {
        return $"""
            Hola {nombreCompleto},

            Recibimos una solicitud para restablecer la contraseña de tu cuenta en el Sistema de Mantenimiento Automotriz.
            Abre el siguiente enlace dentro de los próximos {expirationMinutes} minutos (válido para un solo uso):

            {resetUrl}

            Si no solicitaste este cambio, puedes ignorar este correo.
            """;
    }
}
