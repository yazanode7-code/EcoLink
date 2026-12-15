using System.Security.Claims;
using EcoLink.Constants;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Products;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoLink.Controllers;

[Authorize]
public class ProductsController : Controller
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ───────────────────────── المصنع ─────────────────────────

    // GET: /Products
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Index()
    {
        var products = await _productService.GetFactoryProductsAsync(CurrentUserId);
        return View(products);
    }

    // GET: /Products/Create
    [Authorize(Roles = AppRoles.Factory)]
    public IActionResult Create()
    {
        return View(new ProductFormModel());
    }

    // POST: /Products/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Create(ProductFormModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _productService.CreateAsync(CurrentUserId, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = "Product added.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Products/Edit/5
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _productService.GetForEditAsync(CurrentUserId, id);
        if (model is null)
            return NotFound();

        ViewData["ProductId"] = id;
        return View(model);
    }

    // POST: /Products/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Edit(int id, ProductFormModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewData["ProductId"] = id;
            return View(model);
        }

        var result = await _productService.UpdateAsync(CurrentUserId, id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            ViewData["ProductId"] = id;
            return View(model);
        }

        TempData["Success"] = "Product updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Products/ToggleActive/5   ← إخفاء / إظهار
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var result = await _productService.ToggleActiveAsync(CurrentUserId, id);
        if (!result.Succeeded)
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }

    // POST: /Products/Delete/5   ← بس إذا ما إله طلبات
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _productService.DeleteAsync(CurrentUserId, id);

        if (result.Succeeded)
            TempData["Success"] = "Product deleted.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }

    // ───────────────────────── الأدمن ─────────────────────────

    // GET: /Products/All   ← كل المنتجات، مصنع مصنع (عرض بس)
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> All()
    {
        var products = await _productService.GetAllAsync();
        return View(products);
    }
}