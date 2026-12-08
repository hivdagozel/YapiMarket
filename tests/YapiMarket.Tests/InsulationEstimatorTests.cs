using System.ComponentModel.DataAnnotations;
using YapiMarket.Application.Insulation;
using YapiMarket.Domain.Enums;

namespace YapiMarket.Tests;

public class InsulationEstimatorTests
{
    private static List<InsulationProduct> Catalog() => InsulationEstimator.Skus.Select((sku, index) => new InsulationProduct(index + 1, sku, sku,
        sku switch
        {
            "DAL-EPS-05" => 185, "DAL-EPS-08" => 270, "DAL-SW-05" => 375, "DAL-SW-08" => 540,
            "DAL-ADH-25" => 320, "DAL-PLASTER-25" => 370, "DAL-MINERAL-15" => 490, "DAL-MINERAL-10" => 470,
            "DAL-MESH-55" => 1450, "DAL-DOWEL-EPS" => 6.5m, "DAL-DOWEL-SW" => 12.5m, _ => 95
        }, 50000, sku.StartsWith("DAL-EPS-") || sku.StartsWith("DAL-SW-") ? ProductUnit.SquareMeter :
            sku is "DAL-ADH-25" or "DAL-PLASTER-25" or "DAL-MINERAL-15" or "DAL-MINERAL-10" ? ProductUnit.Bag : ProductUnit.Piece, "/test.webp")).ToList();

    [Fact]
    public void EpsEstimateIncludesWasteWholeBagsRollsAndSeparatePrices()
    {
        var result = InsulationEstimator.Calculate(new(), Catalog());
        Assert.Equal(105m, result.MaterialArea);
        Assert.Equal(6, result.Lines.Count);
        Assert.Equal(19m, result.Lines.Single(x => x.Product.Sku == "DAL-ADH-25").PurchaseQuantity);
        Assert.Equal(3m, result.Lines.Single(x => x.Product.Sku == "DAL-MESH-55").PurchaseQuantity);
        Assert.Equal(10m, result.Lines.Single(x => x.Product.Sku == "DAL-MINERAL-15").PurchaseQuantity);
        Assert.Equal(45880m, result.Total);
        Assert.Equal(458.80m, result.CostPerSquareMeter);
    }

    [Fact]
    public void StonewoolUsesHigherMortarConsumptionAndSteelDowels()
    {
        var result = InsulationEstimator.Calculate(new() { BoardSku = "DAL-SW-05" }, Catalog());
        var glue = result.Lines.Single(x => x.Product.Sku == "DAL-ADH-25");
        Assert.Equal(682.5m, glue.RequiredAmount);
        Assert.Equal(28m, glue.PurchaseQuantity);
        Assert.Contains(result.Lines, x => x.Product.Sku == "DAL-DOWEL-SW");
        Assert.DoesNotContain(result.Lines, x => x.Product.Sku == "DAL-DOWEL-EPS");
        Assert.Equal(75820m, result.Total);
    }

    [Theory]
    [InlineData("DAL-EPS-05", "0.5")]
    [InlineData("DAL-SW-08", "0.6")]
    public void SmallAreaRoundsUpToWholePhysicalBoard(string sku, string expected)
    {
        var result = InsulationEstimator.Calculate(new() { Area = .1m, WastePercent = 0, BoardSku = sku }, Catalog());
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), result.Lines[0].PurchaseQuantity);
    }

    [Fact]
    public void MeshOverlapIsAppliedBeforeRoundingToFiftyFiveSquareMeterRoll()
    {
        var oneRoll = InsulationEstimator.Calculate(new() { Area = 50, WastePercent = 0 }, Catalog());
        var twoRolls = InsulationEstimator.Calculate(new() { Area = 50.01m, WastePercent = 0 }, Catalog());
        Assert.Equal(1m, oneRoll.Lines.Single(x => x.Product.Sku == "DAL-MESH-55").PurchaseQuantity);
        Assert.Equal(2m, twoRolls.Lines.Single(x => x.Product.Sku == "DAL-MESH-55").PurchaseQuantity);
    }

    [Fact]
    public void OptionalCornerProfilesUseEnteredLengthInsteadOfFacadeArea()
    {
        var result = InsulationEstimator.Calculate(new() { CornerLength = 10.1m, WastePercent = 0 }, Catalog());
        var corner = result.Lines.Single(x => x.Product.Sku == "DAL-CORNER-25");
        Assert.Equal(5m, corner.PurchaseQuantity);
        Assert.Equal(475m, corner.Subtotal);
    }

    [Fact]
    public void FinishChoiceChangesConsumptionAndUsesItsOwnPrice()
    {
        var result = InsulationEstimator.Calculate(new() { FinishSku = "DAL-MINERAL-10" }, Catalog());
        var finish = result.Lines.Single(x => x.Role == "Dekoratif mineral kaplama");
        Assert.Equal(189m, finish.RequiredAmount);
        Assert.Equal(8m, finish.PurchaseQuantity);
        Assert.Equal(3760m, finish.Subtotal);
    }

    [Fact]
    public void ChangedCatalogPriceIsUsedRatherThanAClientPrice()
    {
        var products = Catalog();
        products[0] = products[0] with { Price = 200 };
        var result = InsulationEstimator.Calculate(new(), products);
        Assert.Equal(21000m, result.Lines[0].Subtotal);
    }

    [Fact]
    public void InsufficientStockIsVisibleWithoutClaimingAnOrderWasReserved()
    {
        var products = Catalog(); products[0] = products[0] with { StockQuantity = 10 };
        Assert.False(InsulationEstimator.Calculate(new(), products).Lines[0].InStock);
    }

    [Theory]
    [InlineData(0, 5)]
    [InlineData(-1, 5)]
    [InlineData(10001, 5)]
    [InlineData(100, -1)]
    [InlineData(100, 21)]
    public void InvalidAreaOrWasteIsRejected(int area, int waste)
        => Assert.Throws<ValidationException>(() => InsulationEstimator.Calculate(new() { Area = area, WastePercent = waste }, Catalog()));

    [Fact]
    public void ArbitraryProductCannotBeSubstitutedAsInsulationBoard()
        => Assert.Throws<ValidationException>(() => InsulationEstimator.Calculate(new() { BoardSku = "DAL-ADH-25" }, Catalog()));

    [Fact]
    public void MissingOrChangedUnitProductCannotProduceMisleadingTotal()
    {
        Assert.Throws<InvalidOperationException>(() => InsulationEstimator.Calculate(new(), Catalog().Where(x => x.Sku != "DAL-ADH-25").ToList()));
        var products = Catalog(); products[0] = products[0] with { Unit = ProductUnit.Piece };
        Assert.Throws<InvalidOperationException>(() => InsulationEstimator.Calculate(new(), products));
    }
}
