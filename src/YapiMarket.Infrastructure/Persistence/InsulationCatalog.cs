using Microsoft.EntityFrameworkCore;
using YapiMarket.Application.Insulation;

namespace YapiMarket.Infrastructure.Persistence;

public sealed class InsulationCatalog(YapiMarketDbContext db) : IInsulationCatalog
{
    public async Task<IReadOnlyList<InsulationProduct>> GetProductsAsync(CancellationToken cancellationToken = default)
    {
        var skus = InsulationEstimator.Skus.ToArray();
        return await db.Products.AsNoTracking().Where(x => x.IsActive && x.Category.IsActive && skus.Contains(x.Sku))
            .Select(x => new InsulationProduct(x.Id, x.Sku, x.Name, x.Price, x.StockQuantity, x.Unit,
                x.Images.OrderByDescending(i => i.ImagePath.StartsWith("/uploads/")).ThenBy(i => i.DisplayOrder).ThenBy(i => i.Id)
                    .Select(i => i.ImagePath).FirstOrDefault() ?? "/images/stitch/paint-roller.png"))
            .ToListAsync(cancellationToken);
    }
}
