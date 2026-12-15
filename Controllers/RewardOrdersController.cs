using System.Security.Claims;
using EcoLink.Constants;
using EcoLink.Models.Enums;
using EcoLink.Services;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.RewardOrders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EcoLink.Controllers;

[Authorize]
public class RewardOrdersController : Controller
{
    private readonly IRewardOrderService _orderService;
    private readonly IPickupService _pickupService;

    public RewardOrdersController(IRewardOrderService orderService, IPickupService pickupService)
    {
        _orderService = orderService;
        _pickupService = pickupService;   // قائمة السواقين الفاضيين للمصنع
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ───────────────────────── مسؤول الفرع ─────────────────────────

    // GET: /RewardOrders/Catalog   ← الجوائز مصنع مصنع + رصيده
    [Authorize(Roles = AppRoles.BranchAdmin)]
    public async Task<IActionResult> Catalog()
    {
        var model = await _orderService.GetCatalogAsync(CurrentUserId);
        if (model is null)
            return NotFound();

        return View(model);
    }

    // POST: /RewardOrders/Order   (productId + quantity من الكرت)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.BranchAdmin)]
    public async Task<IActionResult> Order(int productId, int quantity)
    {
        var result = await _orderService.PlaceOrderAsync(CurrentUserId, productId, quantity);

        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Catalog));
        }

        TempData["Success"] = "Order placed. The points are reserved until the factory responds.";
        return RedirectToAction(nameof(Branch));
    }

    // GET: /RewardOrders/Branch?status=Pending   ← طلبات فرعه
    [Authorize(Roles = AppRoles.BranchAdmin)]
    public async Task<IActionResult> Branch(string? status)
    {
        var filter = ParseStatus(status);

        var model = new RewardOrdersPageModel
        {
            Title = "My Reward Orders",
            ActionName = nameof(Branch),
            StatusFilter = filter,
            ShowFactory = true,
            CanCancel = true,
            Items = await _orderService.GetBranchOrdersAsync(CurrentUserId, filter)
        };

        return View("List", model);
    }

    // POST: /RewardOrders/Cancel/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.BranchAdmin)]
    public async Task<IActionResult> Cancel(int id, string? status)
    {
        var result = await _orderService.CancelAsync(CurrentUserId, id);
        SetMessage(result, "Order cancelled. The points were returned to your wallet.");

        return RedirectToAction(nameof(Branch), new { status });
    }

    // ───────────────────────── المصنع ─────────────────────────

    // GET: /RewardOrders/Factory?status=Pending
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Factory(string? status)
    {
        var filter = ParseStatus(status);

        var model = new RewardOrdersPageModel
        {
            Title = "Reward Orders",
            ActionName = nameof(Factory),
            StatusFilter = filter,
            ShowBranch = true,
            CanManage = true,
            Items = await _orderService.GetFactoryOrdersAsync(CurrentUserId, filter),
            AvailableDrivers = (await _pickupService.GetAvailableDriversAsync(CurrentUserId))
                .Select(d => new SelectListItem(d.Name, d.Id.ToString()))
                .ToList()
        };

        return View("List", model);
    }

    // POST: /RewardOrders/Approve/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Approve(int id, string? status)
    {
        var result = await _orderService.ApproveAsync(CurrentUserId, id);
        SetMessage(result, "Order approved. Assign a driver to deliver it.");

        return RedirectToAction(nameof(Factory), new { status });
    }

    // POST: /RewardOrders/Reject/5   (reason إجباري)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Reject(int id, string? reason, string? status)
    {
        var result = await _orderService.RejectAsync(CurrentUserId, id, reason);
        SetMessage(result, "Order rejected. The points were returned to the branch.");

        return RedirectToAction(nameof(Factory), new { status });
    }

    // POST: /RewardOrders/Assign/5   (driverId من القائمة)
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Factory)]
    public async Task<IActionResult> Assign(int id, int driverId, string? status)
    {
        var result = await _orderService.AssignDriverAsync(CurrentUserId, id, driverId);
        SetMessage(result, "Driver assigned. The order is out for delivery.");

        return RedirectToAction(nameof(Factory), new { status });
    }

    // ───────────────────────── السائق ─────────────────────────

    // POST: /RewardOrders/Deliver/5   ← من صفحة My Task
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = AppRoles.Driver)]
    public async Task<IActionResult> Deliver(int id)
    {
        var result = await _orderService.DeliverAsync(CurrentUserId, id);
        SetMessage(result, "Delivered! Thanks.");

        return RedirectToAction("MyTask", "Pickups");
    }

    // ───────────────────────── الأدمن ─────────────────────────

    // GET: /RewardOrders/All?status=Pending   ← كل الطلبات (عرض بس)
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> All(string? status)
    {
        var filter = ParseStatus(status);

        var model = new RewardOrdersPageModel
        {
            Title = "All Reward Orders",
            ActionName = nameof(All),
            StatusFilter = filter,
            ShowBranch = true,
            ShowFactory = true,
            Items = await _orderService.GetAllAsync(filter)
        };

        return View("List", model);
    }

    // ───────────────────────── Helpers ─────────────────────────

    // بدون فلتر ← Pending، و "All" ← كل الحالات
    private static RewardOrderStatus? ParseStatus(string? status) => status switch
    {
        null or "" => RewardOrderStatus.Pending,
        "All" => null,
        _ => Enum.TryParse<RewardOrderStatus>(status, out var parsed) ? parsed : RewardOrderStatus.Pending
    };

    private void SetMessage(ServiceResult result, string success)
    {
        if (result.Succeeded)
            TempData["Success"] = success;
        else
            TempData["Error"] = result.Error;
    }
}
