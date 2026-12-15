using EcoLink.ViewModels.Wallets;

namespace EcoLink.Services.Interfaces;

public interface IWalletService
{
    // محفظة فرع مسؤول الفرع (الفرع من الداتابيس)، أو null إذا حسابه مش مربوط بفرع / ما في محفظة
    Task<BranchWalletModel?> GetBranchWalletAsync(int branchAdminUserId);

    Task<BranchWalletModel?> GetWalletByBranchIdAsync(int branchId);
}