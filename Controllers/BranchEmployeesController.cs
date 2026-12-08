using System.Security.Claims;
using EcoLink.Constants;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoLink.Controllers;

[Authorize(Roles = AppRoles.BranchAdmin)]
public class BranchEmployeesController : Controller
{
    private readonly IUserService _userService;

    public BranchEmployeesController(IUserService userService)
    {
        _userService = userService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // GET: /BranchEmployees
    public async Task<IActionResult> Index()
    {
        var employees = await _userService.GetBranchEmployeesAsync(CurrentUserId);
        return View(employees);
    }

    // GET: /BranchEmployees/Create
    public IActionResult Create()
    {
        return View(new BranchEmployeeCreateModel());
    }

    // POST: /BranchEmployees/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BranchEmployeeCreateModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _userService.CreateBranchEmployeeAsync(CurrentUserId, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = $"Account for {model.FullName} created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /BranchEmployees/ResetPassword/5
    public async Task<IActionResult> ResetPassword(int id)
    {
        var model = await _userService.GetManagedUserForResetPasswordAsync(CurrentUserId, id);
        if (model is null)
            return NotFound();

        ViewData["UserId"] = id;
        return View("~/Views/Users/ResetPassword.cshtml", model);
    }

    // POST: /BranchEmployees/ResetPassword/5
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

    // POST: /BranchEmployees/ToggleLock/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLock(int id)
    {
        var result = await _userService.ToggleManagedUserLockAsync(CurrentUserId, id);

        if (result.Succeeded)
            TempData["Success"] = "Account status updated.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }
}