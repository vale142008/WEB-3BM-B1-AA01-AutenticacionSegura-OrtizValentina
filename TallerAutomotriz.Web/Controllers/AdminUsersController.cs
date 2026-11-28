using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TallerAutomotriz.Datos.Constants;
using TallerAutomotriz.Negocio.Interfaces;
using TallerAutomotriz.Web.Models.Auth;

namespace TallerAutomotriz.Web.Controllers;

/// <summary>
/// Panel administrativo protegido estrictamente para el rol Administrador.
/// </summary>
[Authorize(Roles = RoleNames.Administrador)]
public class AdminUsersController : Controller
{
    private readonly IUserAdminService _userAdminService;

    public AdminUsersController(IUserAdminService userAdminService)
    {
        _userAdminService = userAdminService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var currentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var summary = await _userAdminService.GetSummaryAsync(cancellationToken);
        var users = await _userAdminService.ListUsersAsync(cancellationToken);

        return View(new AdminUsersViewModel
        {
            Summary = summary,
            Users = users,
            CurrentAdminId = currentAdminId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(string targetUserId, string newRole, CancellationToken cancellationToken)
    {
        var actingAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _userAdminService.UpdateUserRoleAsync(targetUserId, newRole, actingAdminId, cancellationToken);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = string.Join(" ", result.Errors);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(string targetUserId, bool activate, CancellationToken cancellationToken)
    {
        var actingAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var result = await _userAdminService.SetUserActiveStatusAsync(targetUserId, activate, actingAdminId, cancellationToken);

        if (result.Succeeded)
        {
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = string.Join(" ", result.Errors);
        }

        return RedirectToAction(nameof(Index));
    }
}
