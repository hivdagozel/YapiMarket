using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using YapiMarket.Domain.Entities;
using YapiMarket.Domain.Enums;

namespace YapiMarket.Infrastructure.Persistence;

public static class CatalogRangeSeeder
{
    public static async Task SeedAsync(YapiMarketDbContext db, CancellationToken cancellationToken = default)
    {
        await using var stream = typeof(CatalogRangeSeeder).Assembly.GetManifestResourceStream("YapiMarket.Infrastructure.Catalog.catalog-range.json")
            ?? throw new InvalidOperationException("Genişletilmiş katalog bulunamadı.");
        var catalog = await JsonSerializer.DeserializeAsync<RangeData>(stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }, cancellationToken)
            ?? throw new InvalidOperationException("Genişletilmiş katalog okunamadı.");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var existing = await db.Products.ToDictionaryAsync(x => x.Sku, cancellationToken);
        foreach (var product in existing.Values)
        {
            if (product.PaintType is not null) continue;
            product.PaintType = product.PaintGroup is not null ? "İç Cephe Boyası" : product.Sku switch
            {
                "BYA-001" => "İç Cephe Boyası", "BYA-002" => "Dış Cephe Boyası",
                "BYA-003" => "İç / Dış Cephe Astarı", "BYA-004" => "Yapı Kimyasalı",
                "GNL-004" or "GNL-005" or "GNL-006" => "Yardımcı Malzeme",
                "GNL-007" => "Rötuş Boyası", _ => null
            };
        }
        foreach (var seed in catalog.Products)
            Add(seed.Sku, seed.Name, seed.Brand, seed.Description, seed.Type, seed.Anchor, seed.Price, seed.Stock, seed.Unit, seed.Image);
        foreach (var paint in catalog.Paints)
        {
            if (paint.Colors.Count == 0)
                Add(paint.Key, paint.Name, paint.Brand, paint.Description, paint.Type, "BYA-001", paint.Price, paint.Stock, ProductUnit.Piece, paint.Image);
            for (var i = 0; i < paint.Colors.Count; i++)
            {
                var color = paint.Colors[i];
                var product = Add($"{paint.Key}-{i + 1:D2}", $"{paint.Name} — {color.Name}", paint.Brand,
                    $"{paint.Description} Seçili renk: {color.Name} ({color.Code}). Dijital tonlar ekran ve ışığa göre değişebilir.",
                    paint.Type, "BYA-001", paint.Price, paint.Stock, ProductUnit.Piece, paint.Image);
                if (product is null) continue;
                product.PaintGroup = paint.Key;
                product.ColorName = color.Name; product.ColorCode = color.Code; product.ColorHex = color.Hex;
            }
        }
        var changed = db.ChangeTracker.HasChanges();
        await db.SaveChangesAsync(cancellationToken);
        if (changed) await db.CatalogRevisions.Where(x => x.Id == 1).ExecuteUpdateAsync(x => x.SetProperty(v => v.Version, v => v.Version + 1), cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        Product? Add(string sku, string name, string brand, string description, string? type, string anchor,
            decimal price, decimal stock, ProductUnit unit, string image)
        {
            if (existing.ContainsKey(sku)) return null;
            var product = new Product
            {
                Sku = sku, Name = name, Brand = brand, Description = description, PaintType = type,
                CategoryId = existing[anchor].CategoryId, Price = price, StockQuantity = stock,
                LowStockThreshold = 5, Unit = unit,
                Images = [new ProductImage { ImagePath = image, AltText = name + " — ürün fotoğrafı" }]
            };
            db.Products.Add(product); existing.Add(sku, product); return product;
        }
    }

    private sealed record RangeData(List<ProductSeed> Products, List<PaintSeed> Paints);
    private sealed record ProductSeed(string Sku, string Name, string Brand, string Description, string? Type, string Anchor,
        decimal Price, decimal Stock, ProductUnit Unit, string Image);
    private sealed record PaintSeed(string Key, string Name, string Brand, string Description, string Type,
        decimal Price, decimal Stock, string Image, List<ColorSeed> Colors);
    private sealed record ColorSeed(string Name, string Code, string Hex);
}
