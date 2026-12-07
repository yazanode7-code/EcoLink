using EcoLink.Constants;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.MaterialTypes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EcoLink.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class MaterialTypesController : Controller
{
    private readonly IMaterialTypeService _materialTypeService;
    private readonly IFactoryService _factoryService;

    public MaterialTypesController(IMaterialTypeService materialTypeService,
                                   IFactoryService factoryService)   
    {
        _materialTypeService = materialTypeService;
        _factoryService = factoryService;
    }

    // GET: /MaterialTypes
    public async Task<IActionResult> Index()
    {
        var types = await _materialTypeService.GetAllAsync();
        return View(types);
    }

    // GET: /MaterialTypes/Create
    public async Task<IActionResult> Create()          
    {
        var model = new MaterialTypeFormModel();
        await FillFactoryOptionsAsync(model);          
        return View(model);
    }

    // POST: /MaterialTypes/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MaterialTypeFormModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillFactoryOptionsAsync(model);     
            return View(model);
        }

        var result = await _materialTypeService.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillFactoryOptionsAsync(model);       
            return View(model);
        }

        TempData["Success"] = "Material type created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /MaterialTypes/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _materialTypeService.GetForEditAsync(id);
        if (model is null)
            return NotFound();

        ViewData["MaterialTypeId"] = id;
        await FillFactoryOptionsAsync(model);          
        return View(model);
    }

    // POST: /MaterialTypes/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MaterialTypeFormModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewData["MaterialTypeId"] = id;
            await FillFactoryOptionsAsync(model);      
            return View(model);
        }

        var result = await _materialTypeService.UpdateAsync(id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            ViewData["MaterialTypeId"] = id;
            await FillFactoryOptionsAsync(model);       
            return View(model);
        }

        TempData["Success"] = "Material type updated successfully.";
        return RedirectToAction(nameof(Index));
    }
    // POST: /MaterialTypes/ToggleActive/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var result = await _materialTypeService.ToggleActiveAsync(id);

        if (result.Succeeded)
            TempData["Success"] = "Material type status updated.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }

    private async Task FillFactoryOptionsAsync(MaterialTypeFormModel model)
    {
        var factories = await _factoryService.GetLookupAsync();

        model.FactoryOptions = factories
            .Select(f => new SelectListItem(f.Name, f.Id.ToString()))
            .ToList();
    }
}