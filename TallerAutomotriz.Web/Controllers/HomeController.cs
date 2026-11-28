using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TallerAutomotriz.Datos.Constants;
using TallerAutomotriz.Negocio.Identity;
using TallerAutomotriz.Web.Models;

namespace TallerAutomotriz.Web.Controllers;

public class HomeController : Controller
{
    [AllowAnonymous]
    public IActionResult Index()
    {
        return View();
    }

    [Authorize]
    public IActionResult PersonalArea()
    {
        ViewData["UserName"] = User.FindFirstValue(CustomUserClaimsPrincipalFactory.FullNameClaimType)
            ?? User.Identity?.Name
            ?? "Usuario";
        ViewData["UserEmail"] = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
        ViewData["IsAdmin"] = User.IsInRole(RoleNames.Administrador);
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
