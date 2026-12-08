namespace YapiMarket.Domain.Entities;

public class ProductImage
{
    public int Id { get; set; }
    public string ImagePath { get; set; } = string.Empty;
    public string AltText { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
}
