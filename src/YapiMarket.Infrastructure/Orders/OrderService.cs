using System.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using YapiMarket.Application.Cart;
using YapiMarket.Application.Orders;
using YapiMarket.Domain.Entities;
using YapiMarket.Infrastructure.Persistence;

namespace YapiMarket.Infrastructure.Orders;

public class CouponLookup(YapiMarketDbContext db) : ICouponLookup
{
    public Task<Coupon?> FindAsync(string code) => db.Coupons.AsNoTracking().SingleOrDefaultAsync(x => x.Code == code);
}

public class OrderService(YapiMarketDbContext db, ICartService cart, IPublishEndpoint publisher, CatalogCache cache) : IOrderService
{
    public async Task<CheckoutResult> CreateAsync(string userId, int addressId, string? coupon, Guid requestId)
    {
        if (requestId == Guid.Empty) return new(null, "İşlem anahtarı geçersiz. Sayfayı yenileyin.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var existing = await db.Orders.SingleOrDefaultAsync(x => x.UserId == userId && x.RequestId == requestId);
        if (existing is not null) return new(existing.Id, null);
        if (await db.Orders.AnyAsync(x => x.UserId == userId && x.Status == OrderStatus.Created))
            return new(null, "Önce işlenmekte olan siparişinizin tamamlanmasını bekleyin.");
        var address = await db.Addresses.SingleOrDefaultAsync(x => x.Id == addressId && x.UserId == userId);
        if (address is null) return new(null, "Kendi kayıtlı adreslerinizden birini seçin.");
        var snapshot = await cart.GetAsync(userId);
        if (snapshot.Items.Count == 0) return new(null, "Sepetiniz boş.");
        if (snapshot.Items.Any(x => !x.Available || x.ExceedsStock)) return new(null, "Sepette stok sorunu var. Miktarları kontrol edin.");
        var order = new Order
        {
            Id = Guid.NewGuid(), RequestId = requestId, UserId = userId,
            RecipientName = address.RecipientName, PhoneNumber = address.PhoneNumber,
            DeliveryAddress = $"{address.AddressLine}\n{address.District} / {address.City} {address.PostalCode}",
            Subtotal = snapshot.Total,
            Items = snapshot.Items.Select(x => new OrderItem
            {
                ProductId = x.ProductId, ProductName = x.Name, ColorName = x.ColorName, ColorCode = x.ColorCode, Unit = x.Unit, UnitPrice = x.UnitPrice,
                Quantity = x.Quantity, Total = x.Total
            }).ToList()
        };
        if (!string.IsNullOrWhiteSpace(coupon))
        {
            var code = coupon.Trim().ToUpperInvariant();
            var entity = await db.Coupons.SingleOrDefaultAsync(x => x.Code == code);
            var error = entity?.Validate(DateTime.UtcNow) ?? (entity is null ? "Kupon bulunamadı." : null);
            if (error is not null) return new(null, error);
            order.CouponCode = entity!.Code;
            order.Discount = decimal.Round(order.Subtotal * entity.Percentage / 100, 2, MidpointRounding.AwayFromZero);
            entity.UsedCount++;
        }
        order.Total = order.Subtotal - order.Discount;
        if (order.Total <= 0) return new(null, "Sipariş toplamı sıfırdan büyük olmalıdır.");
        db.Orders.Add(order);
        await publisher.Publish(new OrderCreated(order.Id));
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(order.Id, null);
    }

    public async Task<IReadOnlyList<Order>> GetMineAsync(string userId) => await db.Orders.AsNoTracking()
        .Where(x => x.UserId == userId).OrderByDescending(x => x.CreatedAtUtc).ToListAsync();
    public Task<Order?> GetAsync(string userId, Guid id) => db.Orders.AsNoTracking().Include(x => x.Items)
        .SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId);

    public async Task<string?> CancelAsync(string userId, Guid id)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.Orders.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId);
        if (order is null) return "Sipariş bulunamadı.";
        if (!OrderRules.CanCancel(order.Status)) return "Bu sipariş artık iptal edilemez.";
        await OrderOperations.RestoreStockAsync(db, publisher, order);
        await OrderOperations.ReleaseCouponAsync(db, order);
        order.Refunded = order.PaymentSucceeded;
        order.Status = OrderStatus.Cancelled;
        db.Notifications.Add(new UserNotification { UserId = userId, OrderId = id, Message = "Siparişiniz iptal edildi." });
        await cache.InvalidateAsync();
        await publisher.Publish(new OrderChanged(id));
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return null;
    }

    public async Task<string?> ChangeStatusAsync(Guid id, OrderStatus status)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id);
        if (order is null) return "Sipariş bulunamadı.";
        if (!OrderRules.CanTransition(order.Status, status)) return "Bu durum geçişine izin verilmiyor.";
        order.Status = status;
        db.Notifications.Add(new UserNotification { UserId = order.UserId, OrderId = id, Message = $"Sipariş durumunuz: {OrderRules.Label(status)}" });
        await publisher.Publish(new OrderChanged(id));
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return null;
    }
}

public static class OrderOperations
{
    public static async Task RestoreStockAsync(YapiMarketDbContext db, IPublishEndpoint publisher, Order order)
    {
        if (!order.StockReserved || order.StockReleased) return;
        foreach (var item in order.Items.OrderBy(x => x.ProductId))
        {
            var product = await db.Products.SingleAsync(x => x.Id == item.ProductId);
            product.StockQuantity += item.Quantity;
            await publisher.Publish(new StockChanged(product.Id, product.StockQuantity));
        }
        order.StockReleased = true;
    }
    public static async Task ReleaseCouponAsync(YapiMarketDbContext db, Order order)
    {
        if (order.CouponCode is null || order.CouponReleased) return;
        var coupon = await db.Coupons.SingleAsync(x => x.Code == order.CouponCode);
        coupon.UsedCount = Math.Max(0, coupon.UsedCount - 1);
        order.CouponReleased = true;
    }
}
