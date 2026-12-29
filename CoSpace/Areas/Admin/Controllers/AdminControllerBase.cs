using CoSpace.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoSpace.Areas.Admin.Controllers;

/// <summary>Wspólna baza kontrolerów panelu administratora: obszar "Admin" i rola Admin.</summary>
[Area("Admin")]
[Authorize(Roles = Roles.Admin)]
public abstract class AdminControllerBase : Controller
{
    protected IActionResult RedirectBack(string? returnUrl, string fallbackAction, object? routeValues = null)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);
        return RedirectToAction(fallbackAction, routeValues);
    }
}
