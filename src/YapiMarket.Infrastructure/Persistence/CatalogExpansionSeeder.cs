using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using YapiMarket.Domain.Entities;
using YapiMarket.Domain.Enums;

namespace YapiMarket.Infrastructure.Persistence;

public static class CatalogExpansionSeeder
{
    public static async Task SeedAsync(YapiMarketDbContext db, CancellationToken cancellationToken = default)
    {
        await using var stream = typeof(CatalogExpansionSeeder).Assembly.GetManifestResourceStream("YapiMarket.Infrastructure.Catalog.catalog-expansion.json")
            ?? throw new InvalidOperationException("Katalog seçenekleri bulunamadı.");
        var catalog = await JsonSerializer.DeserializeAsync<ExpansionData>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken)
            ?? throw new InvalidOperationException("Katalog seçenekleri okunamadı.");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var products = await db.Products.Include(x => x.Images).ToListAsync(cancellationToken);
        var skus = products.ToDictionary(x => x.Sku, StringComparer.OrdinalIgnoreCase);
        var paintCategory = products.Single(x => x.Sku == "BYA-001").CategoryId;
        var toolCategory = products.Single(x => x.Sku == "ALT-001").CategoryId;
        foreach (var paint in catalog.Paints)
        {
            for (var i = 0; i < paint.Colors.Count; i++)
            {
                var color = paint.Colors[i];
                var sku = $"PAINT-{paint.Key}-{i + 1:D2}";
                if (skus.ContainsKey(sku)) continue;
                var product = new Product
                {
                    Sku = sku, Brand = paint.Brand, Name = $"{paint.Brand} {paint.Name} — {color.Name}",
                    Description = $"{paint.Brand} {paint.Name}. Seçili renk: {color.Name} ({color.Code}). Fiyat 7,5 litrelik bir kova içindir. Dijital renk görünümü ekran ve ışığa göre değişebilir.",
                    PaintGroup = paint.Key, ColorName = color.Name, ColorCode = color.Code, ColorHex = color.Hex,
                    CategoryId = paintCategory, Unit = ProductUnit.Piece, Price = paint.Price,
                    StockQuantity = paint.Stock, LowStockThreshold = 5,
                    Images = [new ProductImage { ImagePath = paint.Image, AltText = paint.Brand + " " + paint.Name + " — ambalaj fotoğrafı" }]
                };
                db.Products.Add(product); skus.Add(sku, product);
            }
        }
        foreach (var tool in catalog.Tools)
        {
            if (skus.ContainsKey(tool.Sku)) continue;
            var product = new Product
            {
                Sku = tool.Sku, Brand = tool.Brand, Name = tool.Name,
                Description = $"{tool.Name}. Montaj, ölçüm ve günlük bakım işlerinde kullanılabilecek el aleti. Ambalaj içeriğini ve ölçüyü ürün adına göre kontrol edin.",
                CategoryId = toolCategory, Unit = ProductUnit.Piece, Price = tool.Price, StockQuantity = tool.Stock, LowStockThreshold = 5,
                Images = [new ProductImage { ImagePath = tool.Image, AltText = tool.Name }]
            };
            db.Products.Add(product); skus.Add(tool.Sku, product);
        }
        foreach (var (sku, image) in catalog.Photos)
        {
            if (!skus.TryGetValue(sku, out var product)) continue;
            var drawings = product.Images.Where(x => x.ImagePath.StartsWith("/images/catalog/", StringComparison.Ordinal)).ToList();
            foreach (var drawing in drawings) { db.ProductImages.Remove(drawing); product.Images.Remove(drawing); }
            if (!product.Images.Any(x => x.ImagePath == image))
                product.Images.Add(new ProductImage { ImagePath = image, AltText = product.Name + " — temsili ürün fotoğrafı", DisplayOrder = product.Images.Count == 0 ? 0 : 100 });
        }
        var changed = db.ChangeTracker.HasChanges();
        await db.SaveChangesAsync(cancellationToken);
        if (changed) await db.CatalogRevisions.Where(x => x.Id == 1).ExecuteUpdateAsync(x => x.SetProperty(v => v.Version, v => v.Version + 1), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private sealed record ExpansionData(List<PaintSeed> Paints, List<ToolSeed> Tools, Dictionary<string, string> Photos);
    private sealed record PaintSeed(string Key, string Brand, string Name, decimal Price, decimal Stock, string Image, List<ColorSeed> Colors);
    private sealed record ColorSeed(string Name, string Code, string Hex);
    private sealed record ToolSeed(string Sku, string Name, string Brand, decimal Price, decimal Stock, string Image);
}
