using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using YapiMarket.Application.Orders;
using YapiMarket.Domain.Entities;
using YapiMarket.Infrastructure.Persistence;

namespace YapiMarket.Infrastructure.Orders;

public class OrderRecoveryWorker(IServiceScopeFactory scopes, ILogger<OrderRecoveryWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<YapiMarketDbContext>();
                var publisher = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();
                var cutoff = DateTime.UtcNow.AddSeconds(-30);
                var orders = await db.Orders.Where(x => x.Status == OrderStatus.Created && x.CreatedAtUtc < cutoff)
                    .OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id).Take(20).ToListAsync(stoppingToken);
                foreach (var order in orders)
                {
                    var state = await db.OrderStates.AsNoTracking().SingleOrDefaultAsync(x => x.CorrelationId == order.Id, stoppingToken);
                    switch (state?.CurrentState)
                    {
                        case "Reserving": await publisher.Publish(new ReserveStock(order.Id), stoppingToken); break;
                        case "Paying": await publisher.Publish(new ProcessPayment(order.Id), stoppingToken); break;
                        case "Compensating": await publisher.Publish(new ReleaseStock(order.Id, "Ödeme başarısız; stok iadesi yeniden deneniyor."), stoppingToken); break;
                        case "Completing": await publisher.Publish(new CompleteOrder(order.Id, order.PaymentSucceeded && !order.StockReleased, order.FailureReason ?? "İşlem başarısız."), stoppingToken); break;
                        case null: await publisher.Publish(new OrderCreated(order.Id), stoppingToken); break;
                    }
                }
                await db.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            { logger.LogWarning(ex, "Yarım siparişleri kurtarma kontrolü yeniden denenecek."); }
        }
    }
}
