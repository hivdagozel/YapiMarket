using YapiMarket.Domain.Entities;

namespace YapiMarket.Application.Orders;

public record CheckoutResult(Guid? OrderId, string? Error);
public interface IOrderService
{
    Task<CheckoutResult> CreateAsync(string userId, int addressId, string? coupon, Guid requestId);
    Task<IReadOnlyList<Order>> GetMineAsync(string userId);
    Task<Order?> GetAsync(string userId, Guid id);
    Task<string?> CancelAsync(string userId, Guid id);
    Task<string?> ChangeStatusAsync(Guid id, OrderStatus status);
}
