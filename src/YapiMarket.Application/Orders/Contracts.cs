namespace YapiMarket.Application.Orders;

public record OrderCreated(Guid CorrelationId);
public record ReserveStock(Guid CorrelationId);
public record StockReserved(Guid CorrelationId);
public record StockRejected(Guid CorrelationId, string Reason);
public record ProcessPayment(Guid CorrelationId);
public record PaymentApproved(Guid CorrelationId);
public record PaymentDeclined(Guid CorrelationId, string Reason);
public record ReleaseStock(Guid CorrelationId, string Reason);
public record StockReleased(Guid CorrelationId, string Reason);
public record CompleteOrder(Guid CorrelationId, bool Succeeded, string? Reason);
public record OrderCompleted(Guid CorrelationId, bool Succeeded);
public record OrderChanged(Guid CorrelationId, bool NewOrder = false);
public record StockChanged(int ProductId, decimal Quantity);

public interface IRealtimeNotifier
{
    Task OrderChangedAsync(Guid orderId, string userId, string status, bool newOrder);
    Task StockChangedAsync(int productId, decimal quantity);
}
