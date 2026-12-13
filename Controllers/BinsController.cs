using System.Security.Claims;
using EcoLink.Constants;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Bins;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QRCoder;

namespace EcoLink.Controllers;

// Admin ← كل الحاويات  |  BranchAdmin ← حاويات فرعه (الـ Service بيحصر)
[Authorize(Roles = AppRoles.Admin + "," + AppRoles.BranchAdmin)]
public class BinsController : Controller
{
    private readonly IBinService _binService;
    private readonly IBranchService _branchService;
    private readonly IMaterialTypeService _materialTypeService;

    public BinsController(IBinService binService,
                          IBranchService branchService,
                          IMaterialTypeService materialTypeService)
    {
        _binService = binService;
        _branchService = branchService;
        _materialTypeService = materialTypeService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // GET: /Bins
    public async Task<IActionResult> Index()
    {
        var bins = await _binService.GetAllAsync(CurrentUserId);
        return View(bins);
    }

    // GET: /Bins/Create
    public async Task<IActionResult> Create()
    {
        var model = new BinFormModel();
        await FillOptionsAsync(model);
        return View(model);
    }

    // POST: /Bins/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BinFormModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillOptionsAsync(model);
            return View(model);
        }

        var result = await _binService.CreateAsync(CurrentUserId, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillOptionsAsync(model);
            return View(model);
        }

        TempData["Success"] = "Bin created. Print its QR code and stick it on the bin.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Bins/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _binService.GetForEditAsync(CurrentUserId, id);
        if (model is null)
            return NotFound();

        ViewData["BinId"] = id;
        model.MaterialTypeOptions = await GetMaterialOptionsAsync();
        return View(model);
    }

    // POST: /Bins/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BinEditModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewData["BinId"] = id;
            model.MaterialTypeOptions = await GetMaterialOptionsAsync();
            return View(model);
        }

        var result = await _binService.UpdateAsync(CurrentUserId, id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            ViewData["BinId"] = id;
            model.MaterialTypeOptions = await GetMaterialOptionsAsync();
            return View(model);
        }

        TempData["Success"] = "Bin updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // POST: /Bins/ToggleService/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleService(int id)
    {
        var result = await _binService.ToggleServiceAsync(CurrentUserId, id);

        if (result.Succeeded)
            TempData["Success"] = "Bin status updated.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index));
    }

    // ───────────────────────── QR ─────────────────────────

    // GET: /Bins/Qr/5  ← صفحة الطباعة
    public async Task<IActionResult> Qr(int id)
    {
        var model = await _binService.GetQrAsync(CurrentUserId, id);
        if (model is null)
            return NotFound();

        model.ReportUrl = BuildReportUrl(model.QRCode);
        return View(model);
    }

    // GET: /Bins/QrImage/5  ← صورة الـ QR نفسها (PNG)
    public async Task<IActionResult> QrImage(int id)
    {
        var model = await _binService.GetQrAsync(CurrentUserId, id);
        if (model is null)
            return NotFound();

        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(BuildReportUrl(model.QRCode), QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data).GetGraphic(20);

        return File(png, "image/png");
    }

    // POST: /Bins/RegenerateQr/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegenerateQr(int id)
    {
        var result = await _binService.RegenerateQrAsync(CurrentUserId, id);

        if (result.Succeeded)
            TempData["Success"] = "A new QR code was generated. The old sticker no longer works.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Qr), new { id });
    }

    // ───────────────────────── Helpers ─────────────────────────

    // الرابط اللي بيفتحه الموظف لما يصوّر الـ QR
    private string BuildReportUrl(string code)
        => $"{Request.Scheme}://{Request.Host}/Pickups/Report?code={code}";

    private async Task FillOptionsAsync(BinFormModel model)
    {
        // قائمة الفروع للأدمن العام بس. مسؤول الفرع فرعه ثابت
        if (User.IsInRole(AppRoles.Admin))
        {
            model.BranchOptions = (await _branchService.GetLookupAsync())
                .Select(b => new SelectListItem(b.Name, b.Id.ToString()))
                .ToList();
        }

        model.MaterialTypeOptions = await GetMaterialOptionsAsync();
    }

    private async Task<List<SelectListItem>> GetMaterialOptionsAsync()
    {
        return (await _materialTypeService.GetReadyLookupAsync())
            .Select(m => new SelectListItem(m.Name, m.Id.ToString()))
            .ToList();
    }
}
