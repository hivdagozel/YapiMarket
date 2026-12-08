namespace YapiMarket.Domain.Entities;

public enum OrderStatus { Created, Approved, Preparing, Shipped, Delivered, Failed, Cancelled }

public class Order
{
    public Guid Id { get; set; }
    public Guid RequestId { get; set; }
    public string UserId { get; set; } = "";
    public OrderStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string RecipientName { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public string DeliveryAddress { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Total { get; set; }
    public string? CouponCode { get; set; }
    public bool CouponReleased { get; set; }
    public bool StockReserved { get; set; }
    public bool StockReleased { get; set; }
    public bool PaymentProcessed { get; set; }
    public bool PaymentSucceeded { get; set; }
    public bool Refunded { get; set; }
    public string? FailureReason { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}

public class OrderItem
{
    public int Id { get; set; }
    public Guid OrderId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string? ColorName { get; set; }
    public string? ColorCode { get; set; }
    public string Unit { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public decimal Quantity { get; set; }
    public decimal Total { get; set; }
    public Order Order { get; set; } = null!;
}

public class CatalogRevision
{
    public int Id { get; set; }
    public long Version { get; set; }
}

public class UserNotification
{
    public long Id { get; set; }
    public string UserId { get; set; } = "";
    public Guid OrderId { get; set; }
    public string Message { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
