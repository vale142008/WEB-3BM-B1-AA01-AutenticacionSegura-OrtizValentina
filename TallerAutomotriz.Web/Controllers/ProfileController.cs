using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TallerAutomotriz.Negocio.DTOs;
using TallerAutomotriz.Negocio.Interfaces;
using TallerAutomotriz.Web.Models.Auth;

namespace TallerAutomotriz.Web.Controllers;

/// <summary>
/// Gestión de perfil propio y cambio de contraseña para cualquier usuario autenticado.
/// </summary>
[Authorize]
public class ProfileController : Controller
{
    private readonly IProfileService _profileService;

    public ProfileController(IProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var profile = await _profileService.GetProfileAsync(userId, cancellationToken);
        if (profile is null)
        {
            return Challenge();
        }

        return View(new ProfileViewModel { Profile = profile });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(
        [Bind(Prefix = "ChangePassword")] ChangePasswordViewModel model,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var profile = await _profileService.GetProfileAsync(userId, cancellationToken);
        if (profile is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return View("Index", new ProfileViewModel
            {
                Profile = profile,
                ChangePassword = model
            });
        }

        var result = await _profileService.ChangePasswordAsync(
            new ChangePasswordRequest(userId, model.CurrentPassword, model.NewPassword),
            cancellationToken);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }

            return View("Index", new ProfileViewModel
            {
                Profile = profile,
                ChangePassword = model
            });
        }

        TempData["SuccessMessage"] = result.Message ?? "Contraseña actualizada correctamente.";
        return RedirectToAction(nameof(Index));
    }
}
