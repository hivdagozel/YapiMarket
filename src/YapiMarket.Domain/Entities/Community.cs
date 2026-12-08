namespace YapiMarket.Domain.Entities;

public class Favorite
{
    public string UserId { get; set; } = "";
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
}
public class ProductReview
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public int ProductId { get; set; }
    public string Author { get; set; } = "";
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public class Coupon
{
    public string Code { get; set; } = "";
    public int Percentage { get; set; }
    public DateTime ValidUntilUtc { get; set; }
    public int UsageLimit { get; set; }
    public int UsedCount { get; set; }
    public bool IsActive { get; set; } = true;

    public string? Validate(DateTime now) => !IsActive ? "Kupon aktif değil."
        : now >= ValidUntilUtc ? "Kuponun süresi dolmuş."
        : UsedCount >= UsageLimit ? "Kupon kullanım limiti dolmuş."
        : Percentage is < 1 or > 100 ? "Kupon oranı geçersiz." : null;
}
