using YapiMarket.Application.Catalog;

namespace YapiMarket.Web.Models;

public static class CatalogPresentation
{
    public static string Brand(string brand) => brand == "YapıMarket Demo" ? "YapıMarket Seçkisi" : brand;
    public static (string Icon, string Description, string ShortName) Category(string name) => name switch
    {
        "Bağlantı Elemanları" => ("hardware", "Vida, dübel ve bağlantı parçaları", "Bağlantı"),
        "Boya ve Yapı Kimyasalları" => ("paint", "Rulo, fırça, boya ve silikon", "Boya & Kimyasal"),
        "Çimento ve Harç" => ("building", "Çimento, yapıştırıcı ve derz dolgu", "Çimento & Harç"),
        "El Aletleri" => ("tools", "Çekiç, tornavida ve ölçüm aletleri", "El Aletleri"),
        "Elektrik" => ("bulb", "Ampul, kablo ve priz çeşitleri", "Elektrik"),
        "Hırdavat ve Günlük İhtiyaç" => ("wrench", "Evde küçük tamirat ve montaj", "Hırdavat"),
        "Seramik ve Zemin" => ("grid", "Seramik, parke ve zemin ürünleri", "Seramik & Zemin"),
        "Tesisat" => ("plumbing", "Boru, vana ve duş malzemeleri", "Tesisat"),
        "Yalıtım" => ("layers", "Isı, ses ve su yalıtım ürünleri", "Yalıtım"),
        _ => ("grid", "Kategorideki ürünleri keşfedin", name)
    };

    public static string Image(ProductSummary product)
    {
        var image = product.Images.FirstOrDefault()?.Path;
        if (product.Sku == "GNL-004" && (image is null || image.StartsWith("/images/catalog/", StringComparison.Ordinal)))
            return "/images/stitch/paint-roller.png";
        return image ?? "/images/catalog/tools.svg";
    }
}
