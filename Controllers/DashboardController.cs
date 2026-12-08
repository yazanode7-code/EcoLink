using EcoLink.Constants;
using EcoLink.Models;
using EcoLink.Models.Enums;
using EcoLink.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoLink.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly IUnitOfWork _uow;

    public DashboardController(IUnitOfWork uow)
    {
        _uow = uow;
    }


    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Admin()
    {
        ViewBag.BranchesCount = await _uow.Branches.CountAsync();
        ViewBag.BinsCount = await _uow.Bins.CountAsync();
        ViewBag.FactoriesCount = await _uow.Factories.CountAsync();
        ViewBag.PendingCount = await _uow.PickupRequests
            .CountAsync(p => p.Status == PickupStatus.Pending);

        var branches = await _uow.Branches.GetAllAsync();
        return View(branches);
    }

    [Authorize(Roles = AppRoles.BranchAdmin)]
    public IActionResult BranchAdmin()
    {
        return View();
    }


    [Authorize(Roles = AppRoles.BranchEmployee)]
    public IActionResult Employee()
    {
        return View();
    }

    [Authorize(Roles = AppRoles.Factory)]
    public IActionResult Factory()
    {
        return View();
    }

    [Authorize(Roles = AppRoles.Driver)]
    public IActionResult Driver()
    {
        return View();
    }
}