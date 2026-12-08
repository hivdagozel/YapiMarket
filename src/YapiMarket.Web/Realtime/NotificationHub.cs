using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using YapiMarket.Application.Accounts;
using YapiMarket.Application.Orders;

namespace YapiMarket.Web.Realtime;

public class VisitorTracker
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> connections = new();
    public int Count => connections.Count;
    public void Add(string id) => connections.TryAdd(id, 0);
    public void Remove(string id) => connections.TryRemove(id, out _);
}

[Authorize]
public class NotificationHub(VisitorTracker tracker) : Hub
{
    public override async Task OnConnectedAsync()
    {
        if (Context.User!.IsInRole(AppRoles.Admin)) await Groups.AddToGroupAsync(Context.ConnectionId, "admins");
        tracker.Add(Context.ConnectionId);
        await Clients.Group("admins").SendAsync("VisitorCount", tracker.Count);
        await base.OnConnectedAsync();
    }
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        tracker.Remove(Context.ConnectionId);
        await Clients.Group("admins").SendAsync("VisitorCount", tracker.Count);
        await base.OnDisconnectedAsync(exception);
    }
    public Task JoinProduct(int productId) => productId > 0
        ? Groups.AddToGroupAsync(Context.ConnectionId, $"product-{productId}") : Task.CompletedTask;
    public Task LeaveProduct(int productId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, $"product-{productId}");
}

public class SignalRNotifier(IHubContext<NotificationHub> hub) : IRealtimeNotifier
{
    public async Task OrderChangedAsync(Guid orderId, string userId, string status, bool newOrder)
    {
        await hub.Clients.User(userId).SendAsync("OrderChanged", new { orderId, status, message = $"Siparişiniz: {status}" });
        await hub.Clients.Group("admins").SendAsync("AdminOrderChanged", new { orderId, status, newOrder });
    }
    public Task StockChangedAsync(int productId, decimal quantity)
        => hub.Clients.Group($"product-{productId}").SendAsync("StockChanged", new { productId, quantity });
}
