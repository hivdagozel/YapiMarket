using System.ComponentModel.DataAnnotations;
using YapiMarket.Domain.Enums;

namespace YapiMarket.Application.Insulation;

public sealed class InsulationRequest
{
    [Range(typeof(decimal), "0.1", "10000", ParseLimitsInInvariantCulture = true, ErrorMessage = "Net alan 0,1 ile 10.000 m² arasında olmalıdır.")]
    public decimal Area { get; set; } = 100;
    [StringLength(30)] public string BoardSku { get; set; } = "DAL-EPS-05";
    [StringLength(30)] public string FinishSku { get; set; } = "DAL-MINERAL-15";
    [Range(typeof(decimal), "0", "20", ParseLimitsInInvariantCulture = true, ErrorMessage = "Fire payı %0 ile %20 arasında olmalıdır.")]
    public decimal WastePercent { get; set; } = 5;
    [Range(6, 12, ErrorMessage = "Dübel yoğunluğu 6 ile 12 adet/m² arasında olmalıdır.")]
    public int DowelsPerSquareMeter { get; set; } = 6;
    [Range(typeof(decimal), "0", "10000", ParseLimitsInInvariantCulture = true, ErrorMessage = "Köşe uzunluğu 0 ile 10.000 metre arasında olmalıdır.")]
    public decimal CornerLength { get; set; }
}

public sealed record InsulationProduct(int Id, string Sku, string Name, decimal Price, decimal StockQuantity, ProductUnit Unit, string Image);
public sealed record InsulationChoice(string Sku, string Label);
public sealed record InsulationLine(InsulationProduct Product, string Role, decimal RequiredAmount, string RequiredUnit,
    decimal PurchaseQuantity, string SalesUnit, string ConsumptionNote, decimal Subtotal, decimal CostPerSquareMeter)
{
    public bool InStock => Product.StockQuantity >= PurchaseQuantity;
}
public sealed record InsulationEstimate(decimal Area, decimal MaterialArea, IReadOnlyList<InsulationLine> Lines)
{
    public decimal Total => Lines.Sum(x => x.Subtotal);
    public decimal CostPerSquareMeter => decimal.Round(Total / Area, 2, MidpointRounding.AwayFromZero);
}
public interface IInsulationCatalog
{
    Task<IReadOnlyList<InsulationProduct>> GetProductsAsync(CancellationToken cancellationToken = default);
}

public static class InsulationEstimator
{
    public static IReadOnlyList<InsulationChoice> Boards { get; } = Array.AsReadOnly(new[]
    {
        new InsulationChoice("DAL-EPS-05", "İdeal Carbon EPS köpük — 5 cm"),
        new InsulationChoice("DAL-EPS-08", "İdeal Carbon EPS köpük — 8 cm"),
        new InsulationChoice("DAL-SW-05", "Stonewool SW035 taşyünü — 5 cm"),
        new InsulationChoice("DAL-SW-08", "Stonewool SW035 taşyünü — 8 cm")
    });
    public static IReadOnlyList<InsulationChoice> Finishes { get; } = Array.AsReadOnly(new[]
    {
        new InsulationChoice("DAL-MINERAL-15", "Mineral kaplama — ince tane, 1,5 mm"),
        new InsulationChoice("DAL-MINERAL-10", "Mineral kaplama — kum doku, 1,0 mm")
    });
    public static IReadOnlyList<string> Skus { get; } = Array.AsReadOnly(Boards.Select(x => x.Sku).Concat(Finishes.Select(x => x.Sku))
        .Concat(["DAL-ADH-25", "DAL-PLASTER-25", "DAL-MESH-55", "DAL-DOWEL-EPS", "DAL-DOWEL-SW", "DAL-CORNER-25"]).ToArray());

    public static InsulationEstimate Calculate(InsulationRequest input, IReadOnlyList<InsulationProduct> products)
    {
        Validator.ValidateObject(input, new ValidationContext(input), validateAllProperties: true);
        if (!Boards.Any(x => x.Sku == input.BoardSku) || !Finishes.Any(x => x.Sku == input.FinishSku))
            throw new ValidationException("Listeden geçerli bir levha ve mineral kaplama seçin.");
        var catalog = products.ToDictionary(x => x.Sku, StringComparer.Ordinal);
        var stonewool = input.BoardSku.StartsWith("DAL-SW-", StringComparison.Ordinal);
        var area = input.Area * (1 + input.WastePercent / 100);
        var rows = new List<InsulationLine>();
        Add(input.BoardSku, "Isı yalıtım levhası", area, "m²", 1, stonewool ? 0.6m : 0.5m, "m²", ProductUnit.SquareMeter,
            stonewool ? "1 levha = 0,6 m²; tam levhaya yuvarlanır." : "1 levha = 0,5 m²; tam levhaya yuvarlanır.");
        var mortarRate = stonewool ? 6.5m : 4.5m;
        var mortarNote = stonewool ? "6,5 kg/m²; taşyünü tüketim aralığının üst sınırı." : "4,5 kg/m²; EPS tüketim aralığının üst sınırı.";
        Add("DAL-ADH-25", "Levha yapıştırıcısı", area * mortarRate, "kg", 25, 1, "torba (25 kg)", ProductUnit.Bag, mortarNote);
        Add("DAL-PLASTER-25", "Fileli sistem sıvası", area * mortarRate, "kg", 25, 1, "torba (25 kg)", ProductUnit.Bag, mortarNote);
        Add("DAL-MESH-55", "Donatı filesi", area * 1.10m, "m²", 55, 1, "rulo (55 m²)", ProductUnit.Piece, "1,10 m²/m²; bindirme için %10 ek pay.");
        var finishRate = input.FinishSku == "DAL-MINERAL-15" ? 2.2m : 1.8m;
        Add(input.FinishSku, "Dekoratif mineral kaplama", area * finishRate, "kg", 25, 1, "torba (25 kg)", ProductUnit.Bag,
            $"{finishRate.ToString(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"))} kg/m²; üretici tüketim aralığının üst sınırı.");
        Add(stonewool ? "DAL-DOWEL-SW" : "DAL-DOWEL-EPS", "Levha sabitleme dübeli", area * input.DowelsPerSquareMeter, "adet", 1, 1, "adet", ProductUnit.Piece,
            $"{input.DowelsPerSquareMeter} adet/m²; seçilen hesap varsayımı.");
        if (input.CornerLength > 0)
            Add("DAL-CORNER-25", "Fileli köşe profili", input.CornerLength * (1 + input.WastePercent / 100), "metre", 2.5m, 1, "adet (2,5 m)", ProductUnit.Piece,
                "Girdiğiniz köşe uzunluğuna fire eklenir; 2,5 metrelik profile yuvarlanır.");
        return new(input.Area, area, rows);

        void Add(string sku, string role, decimal needed, string requiredUnit, decimal packageSize, decimal step,
            string salesUnit, ProductUnit expectedUnit, string consumption)
        {
            if (!catalog.TryGetValue(sku, out var product) || product.Price <= 0 || product.Unit != expectedUnit)
                throw new InvalidOperationException("Seçilen sistemdeki bir ürün satışa uygun değil. Başka bir seçenek deneyin veya mağazayla iletişime geçin.");
            var quantity = decimal.Ceiling(needed / packageSize / step) * step;
            var subtotal = decimal.Round(quantity * product.Price, 2, MidpointRounding.AwayFromZero);
            rows.Add(new(product, role, needed, requiredUnit, quantity, salesUnit, consumption, subtotal,
                decimal.Round(subtotal / input.Area, 2, MidpointRounding.AwayFromZero)));
        }
    }
}
