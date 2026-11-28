using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TallerAutomotriz.Infraestructura.Email;
using TallerAutomotriz.Negocio.Interfaces;

namespace TallerAutomotriz.Infraestructura;

/// <summary>
/// Extensiones de registro para la capa de infraestructura de correo (SMTP MailKit y API HTTPS).
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureLayer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<SmtpSettings>(configuration.GetSection(SmtpSettings.SectionName));
        services.Configure<EmailApiSettings>(configuration.GetSection(EmailApiSettings.SectionName));

        services.AddScoped<SmtpEmailService>();
        services.AddHttpClient<HttpApiEmailSender>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddScoped<IEmailService, ConfigurableEmailService>();

        return services;
    }
}
