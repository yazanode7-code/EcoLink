using EcoLink.Constants;
using EcoLink.Services;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EcoLink.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UsersController : Controller
{
    private readonly IUserService _userService;
    private readonly IBranchService _branchService;
    private readonly IFactoryService _factoryService;

    public UsersController(IUserService userService,
                           IBranchService branchService,
                           IFactoryService factoryService)
    {
        _userService = userService;
        _branchService = branchService;
        _factoryService = factoryService;
    }

    // GET: /Users
    public async Task<IActionResult> Index()
    {
        var users = await _userService.GetAllAsync();
        return View(users);
    }

    // GET: /Users/Create
    public async Task<IActionResult> Create()
    {
        var model = new UserCreateModel();
        await FillOptionsAsync(model);
        return View(model);
    }

    // POST: /Users/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserCreateModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillOptionsAsync(model);
            return View(model);
        }

        var result = await _userService.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillOptionsAsync(model);
            return View(model);
        }

        TempData["Success"] = $"Account for {model.FullName} created successfully.";
        return RedirectToAction(nameof(Index));
    }


    // GET: /Users/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _userService.GetForEditAsync(id);
        if (model is null)
            return NotFound();

        ViewData["UserId"] = id;
        await FillEditOptionsAsync(model);
        return View(model);
    }

    // POST: /Users/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserEditModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewData["UserId"] = id;
            await FillEditOptionsAsync(model);
            return View(model);
        }

        var result = await _userService.UpdateAsync(id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            ViewData["UserId"] = id;
            await FillEditOptionsAsync(model);
            return View(model);
        }

        TempData["Success"] = $"{model.FullName} updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FillEditOptionsAsync(UserEditModel model)
    {
        model.BranchOptions = (await _branchService.GetLookupAsync())
            .Select(b => new SelectListItem(b.Name, b.Id.ToString()))
            .ToList();

        model.FactoryOptions = (await _factoryService.GetLookupAsync())
            .Select(f => new SelectListItem(f.Name, f.Id.ToString()))
            .ToList();
    }


    private async Task FillOptionsAsync(UserCreateModel model)
    {
        model.RoleOptions = UserService.AdminCreatableRoles
            .Select(r => new SelectListItem(RoleDisplayName(r), r))
            .ToList();

        model.BranchOptions = (await _branchService.GetLookupAsync())
            .Select(b => new SelectListItem(b.Name, b.Id.ToString()))
            .ToList();

        model.FactoryOptions = (await _factoryService.GetLookupAsync())
            .Select(f => new SelectListItem(f.Name, f.Id.ToString()))
            .ToList();
    }

    private static string RoleDisplayName(string role) => role switch
    {
        AppRoles.BranchAdmin => "Branch Admin",
        AppRoles.BranchEmployee => "Branch Employee",
        _ => role
    };
}