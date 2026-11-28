using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TallerAutomotriz.Datos;
using TallerAutomotriz.Datos.Data;
using TallerAutomotriz.Datos.Entities;
using TallerAutomotriz.Negocio.Identity;
using TallerAutomotriz.Negocio.Interfaces;
using TallerAutomotriz.Negocio.Options;
using TallerAutomotriz.Negocio.Services;

namespace TallerAutomotriz.Negocio;

/// <summary>
/// Extensiones de registro para la capa de negocio y la seguridad transversal con ASP.NET Core Identity.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddBusinessAndSecurityLayer(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDataLayer(configuration);

        var authSection = configuration.GetSection(AuthSecurityOptions.SectionName);
        services.Configure<AuthSecurityOptions>(authSection);
        var authOptions = authSection.Get<AuthSecurityOptions>() ?? new AuthSecurityOptions();

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredUniqueChars = 1;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = authOptions.MaxFailedAccessAttempts;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(authOptions.LockoutMinutes);

                options.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddErrorDescriber<SpanishIdentityErrorDescriber>()
            .AddClaimsPrincipalFactory<CustomUserClaimsPrincipalFactory>()
            .AddDefaultTokenProviders();

        services.Configure<DataProtectionTokenProviderOptions>(options =>
        {
            options.TokenLifespan = TimeSpan.FromMinutes(authOptions.PasswordResetTokenLifespanMinutes);
        });

        services.Configure<SecurityStampValidatorOptions>(options =>
        {
            options.ValidationInterval = TimeSpan.FromSeconds(5);
        });

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "TallerAutomotriz.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;

            options.LoginPath = "/Account/Login";
            options.LogoutPath = "/Account/Logout";
            options.AccessDeniedPath = "/Account/AccessDenied";

            options.ExpireTimeSpan = TimeSpan.FromMinutes(authOptions.SessionTimeoutMinutes);
            options.SlidingExpiration = true;

            options.Events = new CookieAuthenticationEvents
            {
                OnValidatePrincipal = async context =>
                {
                    await SecurityStampValidator.ValidatePrincipalAsync(context);
                    if (context.Principal?.Identity?.IsAuthenticated != true)
                    {
                        return;
                    }

                    var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
                    var user = await userManager.GetUserAsync(context.Principal);
                    if (user is null || !user.IsActive)
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                    }
                }
            };
        });

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IUserAdminService, UserAdminService>();

        return services;
    }
}
