using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using TallerAutomotriz.Datos.Entities;
using TallerAutomotriz.Negocio.DTOs;
using TallerAutomotriz.Negocio.Interfaces;

namespace TallerAutomotriz.Negocio.Services;

/// <summary>
/// Servicio de consulta de perfil propio y cambio de contraseña para usuarios autenticados.
/// </summary>
public class ProfileService : IProfileService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<ProfileService> _logger;

    public ProfileService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ILogger<ProfileService> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
    }

    public async Task<UserProfileDto?> GetProfileAsync(string userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return null;
        }

        var roles = await _userManager.GetRolesAsync(user);
        return new UserProfileDto(
            user.Id,
            user.NombreCompleto,
            user.Email ?? string.Empty,
            roles.ToArray(),
            user.IsActive,
            user.FechaRegistroUtc);
    }

    public async Task<ServiceResult> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await _userManager.FindByIdAsync(request.UserId);
        if (user is null || !user.IsActive)
        {
            return ServiceResult.Fail("No se encontró una cuenta activa para actualizar la contraseña.");
        }

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return ServiceResult.Fail(result.Errors.Select(e => e.Description));
        }

        await _signInManager.RefreshSignInAsync(user);
        _logger.LogInformation("Contraseña actualizada desde perfil por usuario {UserId}.", user.Id);

        return ServiceResult.Ok("Tu contraseña ha sido actualizada correctamente.");
    }
}
