using Microsoft.EntityFrameworkCore;
using YapiMarket.Application.Catalog;
using YapiMarket.Domain.Entities;
using YapiMarket.Domain.Enums;

namespace YapiMarket.Infrastructure.Persistence;

public sealed class CatalogService(YapiMarketDbContext db, CatalogCache cache) : ICatalogService
{
    private const int PageSize = 12;

    private IQueryable<Product> ActiveProducts => db.Products.AsNoTracking()
        .Where(x => x.IsActive && x.Category.IsActive);

    public async Task<IReadOnlyList<CategorySummary>> GetCategoriesAsync(CancellationToken cancellationToken = default)
        => await cache.GetAsync("categories", async () => (IReadOnlyList<CategorySummary>)await db.Categories.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name)
            .Select(x => new CategorySummary(x.Id, x.Name)).ToListAsync(cancellationToken));

    public Task<CatalogPage> GetHomeAsync(CancellationToken cancellationToken = default)
        => cache.GetAsync("home:featured-v2", async () =>
        {
            var page = await GetPageAsync(new CatalogFilter(), cancellationToken);
            var paints = await ActiveProducts.Include(x => x.Category).Include(x => x.Images)
                .Where(p => p.PaintType == "İç Cephe Boyası" && p.PaintGroup != null && !ActiveProducts.Any(v => v.PaintGroup == p.PaintGroup && v.Id < p.Id))
                .OrderBy(x => x.Brand).Take(3).ToListAsync(cancellationToken);
            var daily = await ActiveProducts.Include(x => x.Category).Include(x => x.Images)
                .Where(x => x.Sku.StartsWith("GNL-")).OrderByDescending(x => x.Id).Take(4).ToListAsync(cancellationToken);
            var selected = paints.Select(Map).Concat(page.Products.Take(paints.Count > 0 ? 1 : 4))
                .Concat(daily.Select(Map)).DistinctBy(x => x.Id).ToList();
            return page with { Products = selected };
        });

    public async Task<CatalogPage> GetPageAsync(CatalogFilter filter, CancellationToken cancellationToken = default)
    {
        filter.Search = filter.Search?.Trim();
        filter.Sort = filter.Sort is "price-asc" or "price-desc" ? filter.Sort : "newest";
        var query = ActiveProducts;
        var brandQuery = filter.CategoryId.HasValue ? query.Where(x => x.CategoryId == filter.CategoryId.Value) : query;
        var brands = await brandQuery.Where(x => x.Brand != "").Select(x => x.Brand).Distinct().OrderBy(x => x).ToListAsync(cancellationToken);
        var typeQuery = string.IsNullOrWhiteSpace(filter.Brand) ? brandQuery : brandQuery.Where(x => x.Brand == filter.Brand.Trim());
        var paintTypes = await typeQuery.Where(x => x.PaintType != null).Select(x => x.PaintType!).Distinct().OrderBy(x => x).ToListAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(x => x.Name.Contains(filter.Search));
        if (filter.CategoryId.HasValue)
            query = query.Where(x => x.CategoryId == filter.CategoryId.Value);
        filter.Brand = filter.Brand?.Trim();
        if (!string.IsNullOrWhiteSpace(filter.Brand))
            query = query.Where(x => x.Brand == filter.Brand);
        filter.PaintType = filter.PaintType?.Trim();
        if (!string.IsNullOrWhiteSpace(filter.PaintType))
            query = query.Where(x => x.PaintType == filter.PaintType);
        if (filter.MinPrice.HasValue)
            query = query.Where(x => x.Price >= filter.MinPrice.Value);
        if (filter.MaxPrice.HasValue)
            query = query.Where(x => x.Price <= filter.MaxPrice.Value);

        var filtered = query;
        query = filtered.Where(p => p.PaintGroup == null || !filtered.Any(v => v.PaintGroup == p.PaintGroup && v.Id < p.Id));

        var count = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling((double)count / PageSize));
        filter.Page = Math.Clamp(filter.Page, 1, totalPages);
        query = filter.Sort switch
        {
            "price-asc" => query.OrderBy(x => x.Price).ThenBy(x => x.Id),
            "price-desc" => query.OrderByDescending(x => x.Price).ThenBy(x => x.Id),
            _ => query.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id)
        };
        var products = await query.Include(x => x.Category).Include(x => x.Images)
            .Skip((filter.Page - 1) * PageSize).Take(PageSize).ToListAsync(cancellationToken);
        return new CatalogPage(products.Select(Map).ToList(), await GetCategoriesAsync(cancellationToken), filter, count, PageSize, brands, paintTypes);
    }

    public async Task<ProductDetails?> GetDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await ActiveProducts.Include(x => x.Category).Include(x => x.Images)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (product is null)
            return null;
        var related = await ActiveProducts.Include(x => x.Category).Include(x => x.Images)
            .Where(x => x.CategoryId == product.CategoryId && x.Id != id && (product.PaintGroup == null || x.PaintGroup != product.PaintGroup))
            .Where(p => p.PaintGroup == null || !ActiveProducts.Any(v => v.PaintGroup == p.PaintGroup && v.Id < p.Id))
            .OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id)
            .Take(4).ToListAsync(cancellationToken);
        if (product.PaintGroup is null) return new ProductDetails(Map(product), related.Select(Map).ToList());
        var colors = await ActiveProducts.Where(x => x.PaintGroup == product.PaintGroup)
            .OrderBy(x => x.Id).Select(x => new PaintVariantSummary(x.Id, x.ColorName!, x.ColorCode!, x.ColorHex!)).ToListAsync(cancellationToken);
        var paintBrands = await ActiveProducts.Where(p => p.PaintGroup != null && p.PaintType == product.PaintType && !ActiveProducts.Any(v => v.PaintGroup == p.PaintGroup && v.Id < p.Id))
            .OrderBy(x => x.Brand).Select(x => new PaintBrandSummary(x.Brand, x.Id)).ToListAsync(cancellationToken);
        return new ProductDetails(Map(product), related.Select(Map).ToList(), colors, paintBrands);
    }

    internal static ProductSummary Map(Product product) => new(product.Id, product.Name, product.Sku,
        product.Brand, product.Description, product.Price, product.StockQuantity,
        product.Unit switch
        {
            ProductUnit.Bag => "torba",
            ProductUnit.Meter => "metre",
            ProductUnit.SquareMeter => "m²",
            ProductUnit.Liter => "litre",
            ProductUnit.Kilogram => "kg",
            ProductUnit.Box => "kutu",
            _ => "adet"
        }, product.CategoryId, product.Category.Name,
        product.Images.OrderByDescending(x => x.ImagePath.StartsWith("/uploads/", StringComparison.Ordinal)).ThenBy(x => x.DisplayOrder).ThenBy(x => x.Id)
            .Select(x => new ProductImageSummary(x.ImagePath, x.AltText)).ToList(), product.PaintGroup, product.ColorName, product.ColorCode, product.ColorHex, product.PaintType);
}
