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

        var result = await _materialTypeService.UpdateAsync(id, model.FactoryId!.Value, model.PointsPerPickup!.Value);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            ViewData["MaterialTypeId"] = id;
            await FillFactoryOptionsAsync(model);
            return View(model);
        }

        TempData["Success"] = $"{model.Name} updated successfully.";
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
