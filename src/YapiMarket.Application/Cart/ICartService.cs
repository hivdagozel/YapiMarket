namespace YapiMarket.Application.Cart;

public sealed record CartItem(int ProductId, string Name, string Unit, decimal Quantity,
    decimal UnitPrice, decimal StockQuantity, bool Available, bool WholeUnits, string? ColorName = null, string? ColorCode = null)
{
    public decimal Total => decimal.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);
    public bool ExceedsStock => Quantity > StockQuantity;
}
public sealed record CartSnapshot(IReadOnlyList<CartItem> Items, string? CouponCode = null, decimal Discount = 0)
{
    public decimal Total => Items.Sum(x => x.Total);
    public decimal Payable => Total - Discount;
}
public sealed record CartResult(bool Succeeded, string Message);
public sealed class CartUnavailableException(Exception innerException)
    : Exception("Sepet servisine şu anda ulaşılamıyor.", innerException);

public interface ICartService
{
    Task<CartSnapshot> GetAsync(string userId);
    Task<int> CountAsync(string userId);
    Task<CartResult> AddAsync(string userId, int productId, decimal quantity);
    Task<CartResult> UpdateAsync(string userId, int productId, decimal quantity);
    Task RemoveAsync(string userId, int productId);
    Task<bool> MergeAsync(string sourceId, string userId);
}
