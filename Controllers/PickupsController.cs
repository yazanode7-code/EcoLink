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
    private readonly IRewardOrderService _rewardOrderService;

    public PickupsController(IPickupService pickupService, IRewardOrderService rewardOrderService)
    {
        _pickupService = pickupService;
        _rewardOrderService = rewardOrderService;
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
        var filter = ParseStatus(status);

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

    // ───────────────────────── 6C: السائق ─────────────────────────

    // GET: /Pickups/MyTask
    [Authorize(Roles = AppRoles.Driver)]
    public async Task<IActionResult> MyTask()
    {
        var model = await _pickupService.GetDriverTaskAsync(CurrentUserId);
        if (model is null)
            ViewData["Delivery"] = await _rewardOrderService.GetDriverDeliveryAsync(CurrentUserId);
        ViewData["History"] = await _pickupService.GetDriverHistoryAsync(CurrentUserId);
        return View(model);  
    }

    // POST: /Pickups/Collect/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Driver)]
    public async Task<IActionResult> Collect(int id)
    {
        var result = await _pickupService.CollectAsync(CurrentUserId, id);

        if (result.Succeeded)
            TempData["Success"] = "Collected! The points were added to the branch.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(MyTask));
    }

    // POST: /Pickups/ReturnTask/5   (reason من الـ textarea)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Driver)]
    public async Task<IActionResult> ReturnTask(int id, string? reason)
    {
        var result = await _pickupService.ReturnAsync(CurrentUserId, id, reason);

        if (result.Succeeded)
            TempData["Success"] = "Task returned to the factory.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(MyTask));
    }

    // ───────────────────────── 6D: مسؤول الفرع + الأدمن ─────────────────────────

    // GET: /Pickups/Branch?status=Pending   ← طلبات فرعه + Cancel
    [Authorize(Roles = AppRoles.BranchAdmin)]
    public async Task<IActionResult> Branch(string? status)
    {
        var filter = ParseStatus(status);

        var model = new PickupsPageModel
        {
            Title = "Branch Pickup Requests",
            ActionName = nameof(Branch),
            StatusFilter = filter,
            ShowBranch = false,
            CanCancel = true,
            Items = await _pickupService.GetBranchPickupsAsync(CurrentUserId, filter)
        };

        return View("List", model);
    }

    // GET: /Pickups/All?status=Pending   ← الأدمن: كل الطلبات (عرض بس)
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> All(string? status)
    {
        var filter = ParseStatus(status);

        var model = new PickupsPageModel
        {
            Title = "All Pickup Requests",
            ActionName = nameof(All),
            StatusFilter = filter,
            ShowBranch = true,
            CanCancel = false,
            Items = await _pickupService.GetAllPickupsAsync(filter)
        };

        return View("List", model);
    }

    // POST: /Pickups/Cancel/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.BranchAdmin)]
    public async Task<IActionResult> Cancel(int id, string? status)
    {
        var result = await _pickupService.CancelAsync(CurrentUserId, id);

        if (result.Succeeded)
            TempData["Success"] = "Pickup request cancelled.";
        else
            TempData["Error"] = result.Error;

        // بنرجع لنفس التبويب اللي كان عليه
        return RedirectToAction(nameof(Branch), new { status });
    }

    // ───────────────────────── Helpers ─────────────────────────

    // بدون فلتر ← Pending (الشغل المفتوح أول إشي)، و "All" ← كل الحالات
    private static PickupStatus? ParseStatus(string? status) => status switch
    {
        null or "" => PickupStatus.Pending,
        "All" => null,
        _ => Enum.TryParse<PickupStatus>(status, out var parsed) ? parsed : PickupStatus.Pending
    };
}