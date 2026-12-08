using Microsoft.EntityFrameworkCore;
using YapiMarket.Domain.Entities;
using YapiMarket.Domain.Enums;

namespace YapiMarket.Infrastructure.Persistence;

public static class CatalogSeeder
{
    public static async Task SeedAsync(YapiMarketDbContext db, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var categories = await db.Categories.ToListAsync(cancellationToken);
        var seededProducts = await db.Products.Include(x => x.Category).ToListAsync(cancellationToken);
        var anchors = new Dictionary<string, string>
        {
            ["Çimento ve Harç"] = "CMT-001", ["Boya ve Yapı Kimyasalları"] = "BYA-001",
            ["Yalıtım"] = "YLT-001", ["Tesisat"] = "TST-001", ["Elektrik"] = "ELK-001",
            ["El Aletleri"] = "ALT-001", ["Seramik ve Zemin"] = "ZMN-001",
            ["Bağlantı Elemanları"] = "BGL-001", ["Hırdavat ve Günlük İhtiyaç"] = "GNL-003"
        };

        Category GetCategory(string name, string description)
        {
            var category = seededProducts.FirstOrDefault(x => x.Sku == anchors[name])?.Category
                ?? categories.FirstOrDefault(x => x.Name == name);
            if (category is not null)
                return category;

            category = new Category { Name = name, Description = description };
            categories.Add(category);
            db.Categories.Add(category);
            return category;
        }

        var mortar = GetCategory("Çimento ve Harç", "Çimento, sıva ve hazır harç çeşitleri.");
        var paint = GetCategory("Boya ve Yapı Kimyasalları", "İç ve dış cephe boyaları, astarlar ve sızdırmazlık ürünleri.");
        var insulation = GetCategory("Yalıtım", "Isı, ses ve su yalıtım malzemeleri.");
        var plumbing = GetCategory("Tesisat", "Temiz su, atık su ve bağlantı malzemeleri.");
        var electrical = GetCategory("Elektrik", "Kablo, priz, anahtar ve aydınlatma ürünleri.");
        var tools = GetCategory("El Aletleri", "Tamirat ve montaj için el aletleri.");
        var flooring = GetCategory("Seramik ve Zemin", "Seramik, parke ve zemin döşeme ürünleri.");
        var hardware = GetCategory("Bağlantı Elemanları", "Vida, dübel, somun ve bağlantı parçaları.");
        var handy = GetCategory("Hırdavat ve Günlük İhtiyaç", "Evde küçük tamirat, montaj ve günlük bakım ürünleri.");

        Product Create(string sku, string name, Category category, ProductUnit unit,
            decimal price, decimal stock, decimal threshold, string description)
        {
            return new Product
            {
                Sku = sku,
                Name = name,
                Category = category,
                Brand = "YapıMarket Demo",
                Unit = unit,
                Price = price,
                StockQuantity = stock,
                LowStockThreshold = threshold,
                Description = description
            };
        }

        var products = new[]
        {
            Create("CMT-001", "Gri Çimento 50 kg", mortar, ProductUnit.Bag, 250m, 120m, 15m,
                "Genel inşaat uygulamaları için 50 kg ambalajlı gri çimento. Fiyat bir torba içindir."),
            Create("CMT-002", "Hazır Sıva Harcı 25 kg", mortar, ProductUnit.Bag, 180m, 80m, 10m,
                "Duvar yüzeylerinde sıva uygulamaları için hazır harç. Fiyat 25 kg torba içindir."),
            Create("CMT-003", "Seramik Yapıştırıcı 25 kg", mortar, ProductUnit.Bag, 220m, 8m, 10m,
                "Seramik döşeme uygulamalarında kullanılan yapıştırma harcı. Fiyat bir torba içindir."),
            Create("CMT-004", "Derz Dolgu 5 kg", mortar, ProductUnit.Bag, 145m, 45m, 5m,
                "Seramik aralarının doldurulması için beyaz derz dolgu. Fiyat 5 kg paket içindir."),
            Create("BYA-001", "Beyaz İç Cephe Boyası 10 L", paint, ProductUnit.Piece, 1250m, 30m, 5m,
                "Mat beyaz iç cephe boyası. Adet fiyatı 10 litrelik bir kova içindir."),
            Create("BYA-002", "Gri Dış Cephe Boyası 15 L", paint, ProductUnit.Piece, 2100m, 18m, 4m,
                "Dış cephe uygulamaları için gri boya. Adet fiyatı 15 litrelik bir kova içindir."),
            Create("BYA-003", "Akrilik Astar 5 L", paint, ProductUnit.Piece, 450m, 25m, 5m,
                "Boya öncesi yüzey hazırlığı için astar. Adet fiyatı 5 litrelik ambalaj içindir."),
            Create("BYA-004", "Şeffaf Silikon 280 ml", paint, ProductUnit.Piece, 95m, 60m, 10m,
                "Birleşim yerlerinde sızdırmazlık uygulamaları için 280 ml silikon kartuşu."),
            Create("YLT-001", "EPS Isı Yalıtım Levhası 5 cm", insulation, ProductUnit.SquareMeter, 160m, 150m, 20m,
                "5 cm kalınlığında EPS levha. Fiyat metrekare içindir."),
            Create("YLT-002", "Taş Yünü Levha 5 cm", insulation, ProductUnit.SquareMeter, 280m, 75.5m, 10m,
                "5 cm kalınlığında taş yünü levha. Fiyat metrekare içindir."),
            Create("YLT-003", "Su Yalıtım Membranı", insulation, ProductUnit.SquareMeter, 190m, 100m, 15m,
                "Su yalıtım uygulamalarında kullanılan membran. Fiyat metrekare içindir."),
            Create("YLT-004", "Köpük Bant 10 m", insulation, ProductUnit.Piece, 85m, 40m, 5m,
                "Kapı ve pencere birleşimleri için köpük bant. Adet fiyatı 10 metrelik rulo içindir."),
            Create("TST-001", "PPRC Boru 20 mm", plumbing, ProductUnit.Meter, 45m, 200m, 20m,
                "20 mm çapında temiz su tesisat borusu. Fiyat metre içindir."),
            Create("TST-002", "PPRC Dirsek 20 mm", plumbing, ProductUnit.Piece, 12.50m, 150m, 20m,
                "20 mm borular için tesisat bağlantı dirseği. Fiyat bir adet içindir."),
            Create("TST-003", "Küresel Vana 1/2 İnç", plumbing, ProductUnit.Piece, 185m, 35m, 5m,
                "Su akışını kontrol etmek için yarım inç küresel vana."),
            Create("TST-004", "PVC Atık Su Borusu 50 mm / 1 m", plumbing, ProductUnit.Piece, 110m, 50m, 8m,
                "50 mm çapında, bir metre uzunluğunda atık su borusu. Fiyat bir parça içindir."),
            Create("ELK-001", "3x2,5 mm² Elektrik Kablosu", electrical, ProductUnit.Meter, 78m, 300m, 30m,
                "Üç damarlı elektrik kablosu. Fiyat metre içindir; uygulama seçimi uzman tarafından yapılmalıdır."),
            Create("ELK-002", "Topraklı Sıva Altı Priz", electrical, ProductUnit.Piece, 95m, 70m, 10m,
                "Beyaz renkli topraklı sıva altı priz."),
            Create("ELK-003", "Tekli Aydınlatma Anahtarı", electrical, ProductUnit.Piece, 65m, 65m, 10m,
                "Beyaz renkli, tekli sıva altı aydınlatma anahtarı."),
            Create("ELK-004", "LED Ampul 9 W", electrical, ProductUnit.Piece, 55m, 0m, 10m,
                "E27 duy tipinde 9 W LED ampul. Bu örnek ürün stokta yok senaryosu içindir."),
            Create("ALT-001", "Çekiç 500 g", tools, ProductUnit.Piece, 240m, 25m, 5m,
                "Genel montaj ve tamirat işleri için 500 gram çekiç."),
            Create("ALT-002", "Tornavida Seti 6 Parça", tools, ProductUnit.Piece, 390m, 20m, 4m,
                "Düz ve yıldız uçlar içeren altı parçalı set. Fiyat bir set içindir."),
            Create("ALT-003", "Şerit Metre 5 m", tools, ProductUnit.Piece, 135m, 35m, 5m,
                "Beş metre ölçüm uzunluğuna sahip şerit metre."),
            Create("ALT-004", "Ayarlı Anahtar 250 mm", tools, ProductUnit.Piece, 320m, 3m, 5m,
                "Farklı somun ölçülerine uyarlanabilen 250 mm ayarlı anahtar."),
            Create("ZMN-001", "Gri Yer Seramiği 60x60 cm", flooring, ProductUnit.SquareMeter, 480m, 85.5m, 10m,
                "60x60 cm ölçüsünde gri yer seramiği. Fiyat metrekare içindir."),
            Create("ZMN-002", "Beyaz Duvar Seramiği 30x60 cm", flooring, ProductUnit.SquareMeter, 390m, 60m, 10m,
                "30x60 cm ölçüsünde beyaz duvar seramiği. Fiyat metrekare içindir."),
            Create("ZMN-003", "Meşe Desenli Laminat Parke 8 mm", flooring, ProductUnit.SquareMeter, 350m, 120m, 15m,
                "8 mm kalınlığında meşe desenli laminat parke. Fiyat metrekare içindir."),
            Create("ZMN-004", "Beyaz Süpürgelik", flooring, ProductUnit.Meter, 75m, 90m, 10m,
                "Zemin ve duvar birleşimleri için beyaz süpürgelik. Fiyat metre içindir."),
            Create("BGL-001", "Ahşap Vidası 4x40 mm / 100 Adet", hardware, ProductUnit.Box, 85m, 50m, 8m,
                "Ahşap bağlantılar için vida. Fiyat 100 adet içeren bir kutu içindir."),
            Create("BGL-002", "Plastik Dübel 8 mm / 100 Adet", hardware, ProductUnit.Box, 60m, 45m, 8m,
                "8 mm plastik dübel. Fiyat 100 adet içeren bir kutu içindir."),
            Create("BGL-003", "M8 Somun", hardware, ProductUnit.Kilogram, 140m, 12.5m, 3m,
                "M8 ölçüsünde somun. Fiyat kilogram içindir."),
            Create("BGL-004", "Çelik Köşe Bağlantı 40x40 mm", hardware, ProductUnit.Piece, 22.50m, 100m, 15m,
                "Montaj işlerinde kullanılan 40x40 mm çelik köşe bağlantı parçası.")
        };

        var daily = new[]
        {
            Create("GNL-001", "Çoklu Priz 3'lü 2 m", electrical, ProductUnit.Piece, 290m, 40m, 5m, "Günlük kullanım için üç çıkışlı uzatma prizi. Ürün görseli temsilidir."),
            Create("GNL-002", "LED Ampul 12 W", electrical, ProductUnit.Piece, 85m, 60m, 8m, "E27 duy tipinde 12 W LED ampul."),
            Create("GNL-003", "Kalem Pil AA 4'lü", handy, ProductUnit.Box, 75m, 80m, 10m, "Dört adet AA pil içeren paket."),
            Create("GNL-004", "Boya Rulosu 20 cm", paint, ProductUnit.Piece, 120m, 35m, 5m, "Küçük boya işlerinde kullanılan 20 cm rulo."),
            Create("GNL-005", "Boya Fırçası 2 İnç", paint, ProductUnit.Piece, 65m, 40m, 5m, "Kenar ve rötuş işleri için fırça."),
            Create("GNL-006", "Maskeleme Bandı 24 mm", paint, ProductUnit.Piece, 45m, 70m, 10m, "Boya öncesi yüzey sınırlarını korumaya yardımcı bant."),
            Create("GNL-007", "Beyaz Rötuş Boyası 0,75 L", paint, ProductUnit.Piece, 240m, 25m, 4m, "Küçük alanlardaki boya rötuşları için 0,75 L ambalaj."),
            Create("GNL-008", "Pencere Yalıtım Bandı 6 m", insulation, ProductUnit.Piece, 95m, 45m, 6m, "Kapı ve pencere boşlukları için altı metrelik bant."),
            Create("GNL-009", "Kapı Altı Rüzgarlık 90 cm", insulation, ProductUnit.Piece, 160m, 30m, 5m, "Kapı altındaki hava geçişini azaltmak için rüzgarlık."),
            Create("GNL-010", "Kombine Pense 180 mm", handy, ProductUnit.Piece, 260m, 25m, 4m, "Evde küçük montaj işleri için kombine pense."),
            Create("GNL-011", "Maket Bıçağı ve Yedek Uç", handy, ProductUnit.Piece, 95m, 40m, 5m, "Kesim ve paket açma işleri için maket bıçağı seti."),
            Create("GNL-012", "Vida Dübel Karma Set", handy, ProductUnit.Box, 150m, 35m, 5m, "Ev tipi montajlar için farklı ölçülerde vida ve dübel seti."),
            Create("GNL-013", "Musluk Perlatörü", plumbing, ProductUnit.Piece, 110m, 30m, 5m, "Uygun bağlantılı musluklar için başlık; ölçüyü montajdan önce kontrol edin."),
            Create("GNL-014", "Duş Hortumu 150 cm", plumbing, ProductUnit.Piece, 220m, 25m, 4m, "Standart bağlantılı 150 cm duş hortumu."),
            Create("GNL-015", "Silikon Tabancası", handy, ProductUnit.Piece, 180m, 25m, 4m, "Kartuş silikon uygulamak için mekanik tabanca."),
            Create("GNL-016", "Çift Taraflı Montaj Bandı", handy, ProductUnit.Piece, 85m, 50m, 6m, "Uygun yüzeylerde hafif montaj uygulamaları için bant.")
        };
        products = products.Concat(daily).ToArray();
        var existingSkus = (await db.Products.Select(x => x.Sku).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var product in products.Where(x => !existingSkus.Contains(x.Sku)))
            db.Products.Add(product);

        await db.SaveChangesAsync(cancellationToken);
        var all = await db.Products.Include(x => x.Images).Include(x => x.Category).ToListAsync(cancellationToken);
        foreach (var product in all.Where(x => x.Images.Count == 0 && products.Any(p => p.Sku == x.Sku)))
        {
            var asset = product.Category.Name.Contains("Boya") ? "paint" : product.Category.Name.Contains("Elektrik") ? "electric" : product.Category.Name.Contains("Tesisat") ? "plumbing" : "tools";
            db.ProductImages.Add(new ProductImage { ProductId = product.Id, ImagePath = $"/images/catalog/{asset}.svg", AltText = product.Name + " — temsili çizim", DisplayOrder = 0 });
        }
        if (!await db.Coupons.AnyAsync(x => x.Code == "EV10", cancellationToken))
            db.Coupons.Add(new Coupon { Code = "EV10", Percentage = 10, UsageLimit = 100, ValidUntilUtc = new DateTime(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
