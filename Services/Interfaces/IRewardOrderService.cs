using EcoLink.Models.Enums;
using EcoLink.ViewModels.RewardOrders;

namespace EcoLink.Services.Interfaces;

public interface IRewardOrderService
{
    // ───── مسؤول الفرع ─────
    Task<CatalogPageModel?> GetCatalogAsync(int branchAdminUserId);
    Task<ServiceResult> PlaceOrderAsync(int branchAdminUserId, int productId, int quantity);
    Task<IReadOnlyList<RewardOrderListItemModel>> GetBranchOrdersAsync(int branchAdminUserId, RewardOrderStatus? status);
    Task<ServiceResult> CancelAsync(int branchAdminUserId, int orderId);

    // ───── المصنع ─────
    Task<IReadOnlyList<RewardOrderListItemModel>> GetFactoryOrdersAsync(int factoryUserId, RewardOrderStatus? status);
    Task<ServiceResult> ApproveAsync(int factoryUserId, int orderId);
    Task<ServiceResult> RejectAsync(int factoryUserId, int orderId, string? reason);
    Task<ServiceResult> AssignDriverAsync(int factoryUserId, int orderId, int driverUserId);

    // ───── السائق ─────
    Task<DeliveryTaskModel?> GetDriverDeliveryAsync(int driverUserId);
    Task<ServiceResult> DeliverAsync(int driverUserId, int orderId);

    // ───── الأدمن ─────
    Task<IReadOnlyList<RewardOrderListItemModel>> GetAllAsync(RewardOrderStatus? status);
}
