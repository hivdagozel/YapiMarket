using YapiMarket.Domain.Entities;

namespace YapiMarket.Application.Orders;

public interface ICouponLookup { Task<Coupon?> FindAsync(string code); }
public sealed record CouponQuote(bool Valid, decimal Discount, string? Error);
public class CouponPricingService(ICouponLookup lookup)
{
    public async Task<CouponQuote> QuoteAsync(string? code, decimal subtotal, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(code)) return new(true, 0, null);
        var coupon = await lookup.FindAsync(code.Trim().ToUpperInvariant());
        if (coupon is null) return new(false, 0, "Kupon bulunamadı.");
        var error = coupon.Validate(now);
        return error is not null ? new(false, 0, error)
            : new(true, decimal.Round(subtotal * coupon.Percentage / 100, 2, MidpointRounding.AwayFromZero), null);
    }
}
public static class OrderRules
{
    public static bool PaymentSucceeds(decimal total) => total > 0 && total <= 50000;
    public static bool CanCancel(OrderStatus status) => status is OrderStatus.Created or OrderStatus.Approved or OrderStatus.Preparing;
    public static bool CanTransition(OrderStatus from, OrderStatus to) => (from, to) is
        (OrderStatus.Approved, OrderStatus.Preparing) or (OrderStatus.Preparing, OrderStatus.Shipped) or (OrderStatus.Shipped, OrderStatus.Delivered);
    public static string Label(OrderStatus status) => status switch
    {
        OrderStatus.Created => "Oluşturuldu", OrderStatus.Approved => "Onaylandı", OrderStatus.Preparing => "Hazırlanıyor",
        OrderStatus.Shipped => "Kargoda", OrderStatus.Delivered => "Teslim edildi", OrderStatus.Failed => "Başarısız", _ => "İptal edildi"
    };
}
