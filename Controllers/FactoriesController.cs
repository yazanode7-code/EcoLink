using EcoLink.Constants;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Factories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoLink.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class FactoriesController : Controller
{
    private readonly IFactoryService _factoryService;

    public FactoriesController(IFactoryService factoryService)
    {
        _factoryService = factoryService;
    }

    // GET: /Factories
    public async Task<IActionResult> Index()
    {
        var factories = await _factoryService.GetAllAsync();
        return View(factories);
    }

    // GET: /Factories/Create
    public IActionResult Create()
    {
        return View(new FactoryFormModel());
    }

    // POST: /Factories/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FactoryFormModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _factoryService.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = "Factory created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Factories/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _factoryService.GetForEditAsync(id);
        if (model is null)
            return NotFound();

        ViewData["FactoryId"] = id;
        return View(model);
    }

    // POST: /Factories/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, FactoryFormModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewData["FactoryId"] = id;
            return View(model);
        }

        var result = await _factoryService.UpdateAsync(id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            ViewData["FactoryId"] = id;
            return View(model);
        }

        TempData["Success"] = "Factory updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Factories/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _factoryService.DeleteAsync(id);

        if (result.Succeeded)
            TempData["Success"] = "Factory deleted successfully.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }
}