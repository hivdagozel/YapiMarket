using YapiMarket.Domain.Enums;

namespace YapiMarket.Domain.Entities;

public class Product
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? PaintGroup { get; set; }
    public string? PaintType { get; set; }
    public string? ColorName { get; set; }
    public string? ColorCode { get; set; }
    public string? ColorHex { get; set; }
    public ProductUnit Unit { get; set; } = ProductUnit.Piece;
    public decimal Price { get; set; }
    public decimal StockQuantity { get; set; }
    public decimal LowStockThreshold { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public ICollection<ProductImage> Images { get; set; } = new List<ProductImage>();
}
