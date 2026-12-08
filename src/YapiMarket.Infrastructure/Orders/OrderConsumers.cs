using MassTransit;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;
using YapiMarket.Application.Orders;
using YapiMarket.Domain.Entities;
using YapiMarket.Infrastructure.Persistence;

namespace YapiMarket.Infrastructure.Orders;

public class ReserveStockConsumer(YapiMarketDbContext db, CatalogCache cache) : IConsumer<ReserveStock>
{
    public async Task Consume(ConsumeContext<ReserveStock> context)
    {
        var order = await db.Orders.Include(x => x.Items).SingleAsync(x => x.Id == context.Message.CorrelationId);
        if (order.Status == OrderStatus.Cancelled || order.StockReleased)
        { await context.Publish(new StockRejected(order.Id, "Sipariş iptal edildi.")); return; }
        if (order.StockReserved) { await context.Publish(new StockReserved(order.Id)); return; }
        var ids = order.Items.Select(x => x.ProductId).ToArray();
        var products = await db.Products.Include(x => x.Category).Where(x => ids.Contains(x.Id)).OrderBy(x => x.Id).ToDictionaryAsync(x => x.Id);
        if (order.Items.Any(x => !products.TryGetValue(x.ProductId, out var p) || !p.IsActive || !p.Category.IsActive || p.StockQuantity < x.Quantity))
        { await context.Publish(new StockRejected(order.Id, "Ürün stokları sipariş için yeterli değil.")); return; }
        foreach (var item in order.Items)
        {
            var product = products[item.ProductId]; product.StockQuantity -= item.Quantity;
            await context.Publish(new StockChanged(product.Id, product.StockQuantity));
        }
        order.StockReserved = true;
        await cache.InvalidateAsync();
        await db.SaveChangesAsync();
        await context.Publish(new StockReserved(order.Id));
    }
}

public class ProcessPaymentConsumer(YapiMarketDbContext db) : IConsumer<ProcessPayment>
{
    public async Task Consume(ConsumeContext<ProcessPayment> context)
    {
        var order = await db.Orders.SingleAsync(x => x.Id == context.Message.CorrelationId);
        if (order.Status == OrderStatus.Cancelled || order.StockReleased)
        { await context.Publish(new PaymentDeclined(order.Id, "Sipariş iptal edildi.")); return; }
        if (!order.PaymentProcessed)
        {
            order.PaymentProcessed = true; order.PaymentSucceeded = OrderRules.PaymentSucceeds(order.Total);
            await db.SaveChangesAsync();
        }
        if (order.PaymentSucceeded) await context.Publish(new PaymentApproved(order.Id));
        else await context.Publish(new PaymentDeclined(order.Id, "Ödeme simülasyonu: toplam 50.000 TL'yi aştığı için ödeme reddedildi."));
    }
}

public class ReleaseStockConsumer(YapiMarketDbContext db, CatalogCache cache, IPublishEndpoint publisher) : IConsumer<ReleaseStock>
{
    public async Task Consume(ConsumeContext<ReleaseStock> context)
    {
        var order = await db.Orders.Include(x => x.Items).SingleAsync(x => x.Id == context.Message.CorrelationId);
        await OrderOperations.RestoreStockAsync(db, publisher, order);
        await cache.InvalidateAsync();
        await db.SaveChangesAsync();
        await context.Publish(new StockReleased(order.Id, context.Message.Reason));
    }
}

public class CompleteOrderConsumer(YapiMarketDbContext db, IConnectionMultiplexer redis) : IConsumer<CompleteOrder>
{
    public async Task Consume(ConsumeContext<CompleteOrder> context)
    {
        var order = await db.Orders.Include(x => x.Items).SingleAsync(x => x.Id == context.Message.CorrelationId);
        if (order.Status == OrderStatus.Created)
        {
            if (context.Message.Succeeded)
            {
                var args = order.Items.SelectMany(x => new RedisValue[] { x.ProductId, (long)(x.Quantity * 1000) }).ToArray();
                await redis.GetDatabase().ScriptEvaluateAsync("""
                    if redis.call('HLEN', KEYS[1]) ~= #ARGV / 2 then return 0 end
                    for i = 1, #ARGV, 2 do
                        if redis.call('HGET', KEYS[1], ARGV[i]) ~= ARGV[i+1] then return 0 end
                    end
                    return redis.call('DEL', KEYS[1])
                    """, [(RedisKey)$"cart:{order.UserId}"], args);
                order.Status = OrderStatus.Approved;
            }
            else
            {
                await OrderOperations.ReleaseCouponAsync(db, order);
                order.Status = OrderStatus.Failed;
                order.FailureReason = context.Message.Reason;
            }
            db.Notifications.Add(new UserNotification { UserId = order.UserId, OrderId = order.Id,
                Message = $"Siparişiniz: {OrderRules.Label(order.Status)}" });
            await db.SaveChangesAsync();
            await context.Publish(new OrderChanged(order.Id, order.Status == OrderStatus.Approved));
        }
        await context.Publish(new OrderCompleted(order.Id, order.Status == OrderStatus.Approved));
    }
}

public class OrderNotificationConsumer(YapiMarketDbContext db, IRealtimeNotifier notifier) : IConsumer<OrderChanged>
{
    public async Task Consume(ConsumeContext<OrderChanged> context)
    {
        var order = await db.Orders.AsNoTracking().SingleAsync(x => x.Id == context.Message.CorrelationId);
        await notifier.OrderChangedAsync(order.Id, order.UserId, OrderRules.Label(order.Status), context.Message.NewOrder);
    }
}
public class StockNotificationConsumer(IRealtimeNotifier notifier) : IConsumer<StockChanged>
{
    public Task Consume(ConsumeContext<StockChanged> context) => notifier.StockChangedAsync(context.Message.ProductId, context.Message.Quantity);
}
