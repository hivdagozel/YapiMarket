using System.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using YapiMarket.Application.Catalog;
using YapiMarket.Application.Orders;
using YapiMarket.Domain.Entities;
using YapiMarket.Domain.Enums;

namespace YapiMarket.Infrastructure.Persistence;

public class AdminCatalog(YapiMarketDbContext db, CatalogCache cache, IPublishEndpoint publisher) : IAdminCatalog
{
    public async Task<AdminDashboard> DashboardAsync()
    {
        var start = DateTime.UtcNow.AddHours(3).Date.AddHours(-3);
        var count = await db.Orders.CountAsync(x => x.CreatedAtUtc >= start);
        var revenue = await db.Orders.Where(x => x.CreatedAtUtc >= start && x.PaymentSucceeded && !x.Refunded && x.Status != OrderStatus.Cancelled)
            .SumAsync(x => (decimal?)x.Total) ?? 0;
        var low = await db.Products.AsNoTracking().Where(x => x.IsActive && x.StockQuantity <= x.LowStockThreshold).OrderBy(x => x.StockQuantity).Take(20).ToListAsync();
        return new(count, revenue, low, await db.Orders.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Take(10).ToListAsync());
    }
    public async Task<IReadOnlyList<Product>> ProductsAsync() => await db.Products.AsNoTracking().Include(x => x.Category).OrderBy(x => x.Name).ToListAsync();
    public async Task<IReadOnlyList<Category>> CategoriesAsync() => await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
    public Task<Product?> ProductAsync(int id) => db.Products.AsNoTracking().Include(x => x.Images).SingleOrDefaultAsync(x => x.Id == id);
    public Task<Category?> CategoryAsync(int id) => db.Categories.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
    public async Task<IReadOnlyList<Order>> OrdersAsync() => await db.Orders.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).ToListAsync();
    public Task<Order?> OrderAsync(Guid id) => db.Orders.AsNoTracking().Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id);

    public async Task<string?> SaveProductAsync(ProductEditor input)
    {
        if (!await db.Categories.AnyAsync(x => x.Id == input.CategoryId)) return "Kategori bulunamadı.";
        if (await db.Products.AnyAsync(x => x.Id != input.Id && x.Sku == input.Sku.Trim())) return "Stok kodu başka bir üründe kullanılıyor.";
        if (decimal.Round(input.Price, 2) != input.Price || decimal.Round(input.StockQuantity, 3) != input.StockQuantity || decimal.Round(input.LowStockThreshold, 3) != input.LowStockThreshold)
            return "Fiyat en çok 2; stok ve stok sınırı en çok 3 ondalıklı olabilir.";
        if (input.Unit is ProductUnit.Piece or ProductUnit.Bag or ProductUnit.Box && input.StockQuantity != decimal.Truncate(input.StockQuantity)) return "Bu satış birimi için stok tam sayı olmalıdır.";
        var p = input.Id == 0 ? new Product() : await db.Products.SingleOrDefaultAsync(x => x.Id == input.Id);
        if (p is null) return "Ürün bulunamadı.";
        if (input.Id != 0 && await db.OrderItems.AnyAsync(x => x.ProductId == input.Id && x.Order.StockReserved && !x.Order.StockReleased && x.Order.Status != OrderStatus.Delivered) && p.Unit != input.Unit)
            return "Açık siparişi bulunan ürünün satış birimi değiştirilemez.";
        p.Sku = input.Sku.Trim(); p.Name = input.Name.Trim(); p.Brand = input.Brand?.Trim() ?? "";
        p.Description = input.Description?.Trim() ?? ""; p.Price = input.Price; p.StockQuantity = input.StockQuantity;
        p.LowStockThreshold = input.LowStockThreshold; p.CategoryId = input.CategoryId; p.Unit = input.Unit; p.IsActive = input.IsActive;
        if (input.Id == 0) db.Products.Add(p);
        await SaveAsync(p);
        return null;
    }
    public async Task<string?> SaveCategoryAsync(CategoryEditor input)
    {
        if (await db.Categories.AnyAsync(x => x.Id != input.Id && x.Name == input.Name.Trim())) return "Bu kategori adı kullanılıyor.";
        var c = input.Id == 0 ? new Category() : await db.Categories.SingleOrDefaultAsync(x => x.Id == input.Id);
        if (c is null) return "Kategori bulunamadı.";
        c.Name = input.Name.Trim(); c.Description = input.Description?.Trim() ?? ""; c.IsActive = input.IsActive;
        if (input.Id == 0) db.Categories.Add(c);
        await SaveAsync(); return null;
    }
    public async Task<string?> DeleteProductAsync(int id)
    {
        var p = await db.Products.SingleOrDefaultAsync(x => x.Id == id);
        if (p is null) return "Ürün bulunamadı.";
        p.IsActive = false; await SaveAsync(p); return null;
    }
    public async Task<string?> DeleteCategoryAsync(int id)
    {
        var c = await db.Categories.SingleOrDefaultAsync(x => x.Id == id);
        if (c is null) return "Kategori bulunamadı.";
        if (await db.Products.AnyAsync(x => x.CategoryId == id && x.IsActive)) return "Önce bu kategorideki aktif ürünleri taşıyın veya pasifleştirin.";
        c.IsActive = false; await SaveAsync(); return null;
    }
    public async Task AddImageAsync(int id, string path)
    {
        var product = await db.Products.SingleAsync(x => x.Id == id);
        var order = await db.ProductImages.Where(x => x.ProductId == id).MaxAsync(x => (int?)x.DisplayOrder) ?? -1;
        db.ProductImages.Add(new ProductImage { ProductId = id, ImagePath = path, AltText = product.Name, DisplayOrder = order + 1 });
        await SaveAsync();
    }
    private async Task SaveAsync(Product? product = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await db.SaveChangesAsync();
        await cache.InvalidateAsync();
        if (product is not null) await publisher.Publish(new StockChanged(product.Id, product.IsActive ? product.StockQuantity : 0));
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
}
