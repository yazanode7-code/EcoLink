using System.Security.Claims;
using EcoLink.Constants;
using EcoLink.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EcoLink.Controllers;

[Authorize]
public class WalletController : Controller
{
    private readonly IWalletService _walletService;

    public WalletController(IWalletService walletService)
    {
        _walletService = walletService;
    }

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // GET: /Wallet   ← محفظة فرعه: الرصيد + السجل

    [Authorize(Roles = AppRoles.BranchAdmin)]
    public async Task<IActionResult> Index()
    {
        var model = await _walletService.GetBranchWalletAsync(CurrentUserId);
        return View(model);   // null = حسابه مش مربوط بفرع أو ما في محفظة
    }

    // GET: /Wallet/Branch/5   ← الأدمن: محفظة أي فرع (من صفحة Branches)
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Branch(int id)
    {
        var model = await _walletService.GetWalletByBranchIdAsync(id);
        if (model is null)
            return NotFound();

        return View("Index", model);   // نفس الصفحة
    }
}