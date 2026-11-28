using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TallerAutomotriz.Datos.Constants;
using TallerAutomotriz.Datos.Entities;
using TallerAutomotriz.Negocio.DTOs;
using TallerAutomotriz.Negocio.Interfaces;
using TallerAutomotriz.Negocio.Options;

namespace TallerAutomotriz.Negocio.Services;

/// <summary>
/// Servicio de autenticación, registro público (siempre rol Cliente) y recuperación de cuentas.
/// </summary>
public class AuthService : IAuthService
{
    private const string GenericLoginError =
        "No fue posible iniciar sesión. Verifica tus credenciales o intenta nuevamente más tarde.";

    private const string GenericRecoveryMessage =
        "Si el correo ingresado corresponde a una cuenta activa, recibirás un enlace de recuperación en tu bandeja de entrada.";

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IEmailService _emailService;
    private readonly AuthSecurityOptions _authOptions;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IEmailService emailService,
        IOptions<AuthSecurityOptions> authOptions,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _emailService = emailService;
        _authOptions = authOptions.Value;
        _logger = logger;
    }

    public async Task<ServiceResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = request.Email.Trim();
        var nombre = request.NombreCompleto.Trim();

        if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(email))
        {
            return ServiceResult.Fail("El nombre completo y el correo electrónico son obligatorios.");
        }

        var existingUser = await _userManager.FindByEmailAsync(email);
        if (existingUser is not null)
        {
            return ServiceResult.Fail("Ya existe una cuenta registrada con este correo electrónico.");
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            NombreCompleto = nombre,
            IsActive = true,
            EmailConfirmed = true,
            FechaRegistroUtc = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return ServiceResult.Fail(createResult.Errors.Select(e => e.Description));
        }

        // Regla de negocio: todo registro público recibe únicamente el rol Cliente.
        var roleResult = await _userManager.AddToRoleAsync(user, RoleNames.Cliente);
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return ServiceResult.Fail("No se pudo asignar el rol inicial de Cliente. Intenta nuevamente.");
        }

        _logger.LogInformation("Nuevo usuario registrado con rol Cliente: {UserId}", user.Id);
        return ServiceResult.Ok("Cuenta creada correctamente. Ahora puedes iniciar sesión.");
    }

    public async Task<ServiceResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = request.Email.Trim();
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(request.Password))
        {
            return ServiceResult.Fail(GenericLoginError);
        }

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null || !user.IsActive)
        {
            return ServiceResult.Fail(GenericLoginError);
        }

        var signInCheck = await _signInManager.CheckPasswordSignInAsync(
            user,
            request.Password,
            lockoutOnFailure: true);

        if (signInCheck.IsLockedOut)
        {
            _logger.LogWarning("Cuenta bloqueada temporalmente por intentos fallidos: {UserId}", user.Id);
            return ServiceResult.Fail(
                "Credenciales inválidas o cuenta bloqueada temporalmente por múltiples intentos fallidos. Intenta nuevamente más tarde.");
        }

        if (!signInCheck.Succeeded)
        {
            return ServiceResult.Fail(GenericLoginError);
        }

        var authProperties = new AuthenticationProperties
        {
            IsPersistent = request.RememberMe,
            AllowRefresh = true
        };

        if (request.RememberMe)
        {
            authProperties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(_authOptions.RememberMeDays);
        }

        await _signInManager.SignInAsync(user, authProperties);
        _logger.LogInformation("Inicio de sesión exitoso para {UserId} (Recordarme={RememberMe})", user.Id, request.RememberMe);
        return ServiceResult.Ok();
    }

    public async Task LogoutAsync()
    {
        await _signInManager.SignOutAsync();
    }

    public async Task<ServiceResult> RequestPasswordResetAsync(
        string email,
        Func<string, string, string> buildResetLink,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalizedInput = email.Trim();
        if (string.IsNullOrWhiteSpace(normalizedInput))
        {
            return ServiceResult.Fail("Ingresa un correo electrónico válido.");
        }

        var user = await _userManager.FindByEmailAsync(normalizedInput);
        if (user is null || !user.IsActive)
        {
            // No revelar si el correo existe o está inactivo.
            return ServiceResult.Ok(GenericRecoveryMessage);
        }

        var rawToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));
        var resetLink = buildResetLink(user.Email!, encodedToken);

        await _emailService.SendPasswordResetEmailAsync(
            user.Email!,
            user.NombreCompleto,
            resetLink,
            _authOptions.PasswordResetTokenLifespanMinutes,
            cancellationToken);

        _logger.LogInformation("Correo de recuperación enviado al buzón del usuario {UserId}.", user.Id);
        return ServiceResult.Ok(GenericRecoveryMessage);
    }

    public async Task<ServiceResult> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var email = request.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null || !user.IsActive)
        {
            return ServiceResult.Fail("El enlace de recuperación es inválido, ya fue utilizado o ha expirado.");
        }

        string decodedToken;
        try
        {
            var tokenBytes = WebEncoders.Base64UrlDecode(request.Token);
            decodedToken = Encoding.UTF8.GetString(tokenBytes);
        }
        catch (FormatException)
        {
            return ServiceResult.Fail("El token de recuperación tiene un formato inválido.");
        }

        var resetResult = await _userManager.ResetPasswordAsync(user, decodedToken, request.NewPassword);
        if (!resetResult.Succeeded)
        {
            return ServiceResult.Fail(resetResult.Errors.Select(e => e.Description));
        }

        // Asegura que cualquier sesión previa quede invalidada tras cambiar la contraseña por recuperación.
        await _userManager.UpdateSecurityStampAsync(user);
        _logger.LogInformation("Contraseña restablecida correctamente mediante token para {UserId}.", user.Id);

        return ServiceResult.Ok("Tu contraseña ha sido restablecida. Ya puedes iniciar sesión con tu nueva clave.");
    }
}
