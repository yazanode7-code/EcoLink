using System.Security.Claims;
using EcoLink.Constants;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoLink.Controllers;

[Authorize(Roles = AppRoles.Factory)]
public class FactoryDriversController : Controller
{
    private readonly IUserService _userService;

    public FactoryDriversController(IUserService userService)
    {
        _userService = userService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // GET: /FactoryDrivers
    public async Task<IActionResult> Index()
    {
        var drivers = await _userService.GetFactoryDriversAsync(CurrentUserId);
        return View(drivers);
    }

    // GET: /FactoryDrivers/Create
    public IActionResult Create()
    {
        return View(new FactoryDriverCreateModel());
    }

    // POST: /FactoryDrivers/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FactoryDriverCreateModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _userService.CreateFactoryDriverAsync(CurrentUserId, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = $"Driver {model.FullName} added successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /FactoryDrivers/ResetPassword/5
    public async Task<IActionResult> ResetPassword(int id)
    {
        var model = await _userService.GetManagedUserForResetPasswordAsync(CurrentUserId, id);
        if (model is null)
            return NotFound();

        ViewData["UserId"] = id;
        return View("~/Views/Users/ResetPassword.cshtml", model);
    }

    // POST: /FactoryDrivers/ResetPassword/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(int id, ResetPasswordModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewData["UserId"] = id;
            return View("~/Views/Users/ResetPassword.cshtml", model);
        }

        var result = await _userService.ResetManagedUserPasswordAsync(CurrentUserId, id, model.NewPassword);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            ViewData["UserId"] = id;
            return View("~/Views/Users/ResetPassword.cshtml", model);
        }

        TempData["Success"] = $"Password for {model.FullName} has been reset.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /FactoryDrivers/ToggleLock/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(int id)
    {
        var result = await _userService.ToggleManagedUserLockAsync(CurrentUserId, id);

        if (result.Succeeded)
            TempData["Success"] = "Driver status updated.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }

    // POST: /FactoryDrivers/ToggleDuty/5   ← بالدوام / مش بالدوام
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleDuty(int id)
    {
        var result = await _userService.ToggleDriverDutyAsync(CurrentUserId, id);

        if (result.Succeeded)
            TempData["Success"] = "Driver duty updated.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }
}