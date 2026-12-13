using System.Security.Claims;
using EcoLink.Constants;
using EcoLink.Models.Enums;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Pickups;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EcoLink.Controllers;

[Authorize]
public class PickupsController : Controller
{
    private readonly IPickupService _pickupService;

    public PickupsController(IPickupService pickupService)
    {
        _pickupService = pickupService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ───────────────────────── 6A: الموظف ─────────────────────────

    // GET: /Pickups/Report?code=...   ← الرابط اللي جوا الـ QR
    [Authorize(Roles = AppRoles.BranchEmployee)]
    public async Task<IActionResult> Report(string code)
    {
        var model = await _pickupService.GetReportPageAsync(CurrentUserId, code);
        return View(model);
    }

    // POST: /Pickups/Report?code=...   ← زر Report Full
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.BranchEmployee)]
    [ActionName("Report")]
    public async Task<IActionResult> ReportPost(string code)
    {
        var result = await _pickupService.ReportAsync(CurrentUserId, code);

        if (result.Succeeded)
            TempData["Success"] = "Thanks! The factory has been notified.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Report), new { code });
    }

    // ───────────────────────── 6B: المصنع ─────────────────────────

    // GET: /Pickups/Factory?status=Pending   (Pending | Assigned | Completed | Cancelled | All)
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Factory(string? status)
    {
        // بدون فلتر ← Pending (الشغل الجديد أول إشي)، و "All" ← كل الحالات
        PickupStatus? filter = status switch
        {
            null or "" => PickupStatus.Pending,
            "All" => null,
            _ => Enum.TryParse<PickupStatus>(status, out var parsed) ? parsed : PickupStatus.Pending
        };

        var model = new FactoryPickupsPageModel
        {
            StatusFilter = filter,
            Items = await _pickupService.GetFactoryPickupsAsync(CurrentUserId, filter),
            AvailableDrivers = (await _pickupService.GetAvailableDriversAsync(CurrentUserId))
                .Select(d => new SelectListItem(d.Name, d.Id.ToString()))
                .ToList()
        };

        return View(model);
    }

    // POST: /Pickups/Assign/5   (driverId من القائمة)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Assign(int id, int driverId)
    {
        var result = await _pickupService.AssignDriverAsync(CurrentUserId, id, driverId);

        if (result.Succeeded)
            TempData["Success"] = "Driver assigned.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Factory));
    }
}
