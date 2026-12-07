using EcoLink.Constants;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Branches;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoLink.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class BranchesController : Controller
{
    private readonly IBranchService _branchService;

    public BranchesController(IBranchService branchService)
    {
        _branchService = branchService;
    }

    // GET: /Branches
    public async Task<IActionResult> Index()
    {
        var branches = await _branchService.GetAllAsync();
        return View(branches);
    }

    // GET: /Branches/Create
    public IActionResult Create()
    {
        return View(new BranchFormModel());
    }

    // POST: /Branches/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BranchFormModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _branchService.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = "Branch created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Branches/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _branchService.GetForEditAsync(id);
        if (model is null)
            return NotFound();

        ViewData["BranchId"] = id;
        return View(model);
    }

    // POST: /Branches/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BranchFormModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewData["BranchId"] = id;
            return View(model);
        }

        var result = await _branchService.UpdateAsync(id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            ViewData["BranchId"] = id;
            return View(model);
        }

        TempData["Success"] = "Branch updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Branches/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _branchService.DeleteAsync(id);

        if (result.Succeeded)
            TempData["Success"] = "Branch deleted successfully.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }
}