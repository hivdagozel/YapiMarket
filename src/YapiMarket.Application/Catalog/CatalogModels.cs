namespace YapiMarket.Application.Catalog;

public sealed class CatalogFilter
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public string? Brand { get; set; }
    public string? PaintType { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string Sort { get; set; } = "newest";
    public int Page { get; set; } = 1;
}

public sealed record CategorySummary(int Id, string Name);
public sealed record ProductImageSummary(string Path, string AltText);
public sealed record ProductSummary(int Id, string Name, string Sku, string Brand,
    string Description, decimal Price, decimal StockQuantity, string Unit,
    int CategoryId, string CategoryName, IReadOnlyList<ProductImageSummary> Images,
    string? PaintGroup = null, string? ColorName = null, string? ColorCode = null, string? ColorHex = null, string? PaintType = null);
public sealed record CatalogPage(IReadOnlyList<ProductSummary> Products,
    IReadOnlyList<CategorySummary> Categories, CatalogFilter Filter, int TotalCount, int PageSize, IReadOnlyList<string>? Brands = null, IReadOnlyList<string>? PaintTypes = null)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));
}
public sealed record PaintVariantSummary(int Id, string ColorName, string ColorCode, string ColorHex);
public sealed record PaintBrandSummary(string Brand, int ProductId);
public sealed record ProductDetails(ProductSummary Product, IReadOnlyList<ProductSummary> RelatedProducts,
    IReadOnlyList<PaintVariantSummary>? Colors = null, IReadOnlyList<PaintBrandSummary>? PaintBrands = null);
