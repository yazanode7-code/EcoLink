using System.Security.Claims;
using EcoLink.Constants;
using EcoLink.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoLink.Controllers;

// الصفحة الرئيسية لكل دور (اللوجن بيحوّل لهون حسب الدور)
[Authorize]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Admin()
    {
        return View(await _dashboardService.GetAdminAsync());
    }

    [Authorize(Roles = AppRoles.BranchAdmin)]
    public async Task<IActionResult> BranchAdmin()
    {
        var model = await _dashboardService.GetBranchAdminAsync(CurrentUserId);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [Authorize(Roles = AppRoles.BranchEmployee)]
    public async Task<IActionResult> Employee()
    {
        return View(await _dashboardService.GetEmployeeAsync(CurrentUserId));
    }

    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Factory()
    {
        var model = await _dashboardService.GetFactoryAsync(CurrentUserId);
        if (model is null)
            return NotFound();

        return View(model);
    }

    // السائق شغله كله بصفحة My Task
    [Authorize(Roles = AppRoles.Driver)]
    public IActionResult Driver()
    {
        return RedirectToAction("MyTask", "Pickups");
    }
}
