namespace YapiMarket.Application.Catalog;

public interface ICatalogService
{
    Task<CatalogPage> GetHomeAsync(CancellationToken cancellationToken = default);
    Task<CatalogPage> GetPageAsync(CatalogFilter filter, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CategorySummary>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<ProductDetails?> GetDetailsAsync(int id, CancellationToken cancellationToken = default);
}
