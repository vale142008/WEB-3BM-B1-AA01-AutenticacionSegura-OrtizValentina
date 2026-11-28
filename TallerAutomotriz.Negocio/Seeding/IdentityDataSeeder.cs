using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TallerAutomotriz.Datos.Constants;
using TallerAutomotriz.Datos.Entities;

namespace TallerAutomotriz.Negocio.Seeding;

/// <summary>
/// Inicializa roles obligatorios y el administrador inicial desde configuración segura (User Secrets / variables de entorno).
/// </summary>
public static class IdentityDataSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("IdentityDataSeeder");

        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                if (!roleResult.Succeeded)
                {
                    var errors = string.Join("; ", roleResult.Errors.Select(e => e.Description));
                    throw new InvalidOperationException($"No se pudo crear el rol '{roleName}': {errors}");
                }
            }
        }

        await EnsureSeedUserAsync(
            userManager,
            configuration.GetSection("SeedUsers:Admin"),
            RoleNames.Administrador,
            "Administrador Inicial del Taller",
            logger);

        await EnsureSeedUserAsync(
            userManager,
            configuration.GetSection("SeedUsers:DemoClient"),
            RoleNames.Cliente,
            "Cliente de Prueba",
            logger);
    }

    private static async Task EnsureSeedUserAsync(
        UserManager<ApplicationUser> userManager,
        IConfigurationSection section,
        string roleName,
        string defaultName,
        ILogger logger)
    {
        var email = section["Email"]?.Trim();
        var password = section["Password"];
        var fullName = section["NombreCompleto"]?.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            if (roleName == RoleNames.Administrador)
            {
                logger.LogWarning(
                    "No se encontraron credenciales en 'SeedUsers:Admin' (User Secrets o variables de entorno). " +
                    "Configúralas antes de ejecutar pruebas administrativas.");
            }

            return;
        }

        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            if (!await userManager.IsInRoleAsync(existingUser, roleName))
            {
                await userManager.AddToRoleAsync(existingUser, roleName);
            }

            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            NombreCompleto = string.IsNullOrWhiteSpace(fullName) ? defaultName : fullName,
            IsActive = true,
            EmailConfirmed = true,
            FechaRegistroUtc = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
            logger.LogError("Error al inicializar usuario '{Email}' ({Role}): {Errors}", email, roleName, errors);
            return;
        }

        await userManager.AddToRoleAsync(user, roleName);
        logger.LogInformation("Usuario inicial '{Email}' creado con rol '{Role}'.", email, roleName);
    }
}
