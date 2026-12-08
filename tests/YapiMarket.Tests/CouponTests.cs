using Moq;
using YapiMarket.Application.Orders;
using YapiMarket.Domain.Entities;

namespace YapiMarket.Tests;

public class CouponTests
{
    private static readonly DateTime Now = new(2026, 12, 6, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task No_code_does_not_query_repository()
    {
        var lookup = new Mock<ICouponLookup>(MockBehavior.Strict);
        var result = await new CouponPricingService(lookup.Object).QuoteAsync(null, 100, Now);
        Assert.True(result.Valid); Assert.Equal(0, result.Discount);
        lookup.Verify(x => x.FindAsync(It.IsAny<string>()), Times.Never);
    }
    [Fact]
    public async Task Valid_coupon_is_normalized_and_discount_is_rounded()
    {
        var lookup = new Mock<ICouponLookup>();
        lookup.Setup(x => x.FindAsync("EV10")).ReturnsAsync(new Coupon { Code = "EV10", Percentage = 10, UsageLimit = 10, ValidUntilUtc = Now.AddDays(1) });
        var result = await new CouponPricingService(lookup.Object).QuoteAsync(" ev10 ", 123.45m, Now);
        Assert.True(result.Valid); Assert.Equal(12.35m, result.Discount);
        lookup.Verify(x => x.FindAsync("EV10"), Times.Once);
    }
    [Fact]
    public async Task Unknown_coupon_is_rejected()
    {
        var lookup = new Mock<ICouponLookup>(); lookup.Setup(x => x.FindAsync("NONE")).ReturnsAsync((Coupon?)null);
        Assert.False((await new CouponPricingService(lookup.Object).QuoteAsync("NONE", 100, Now)).Valid);
    }
    [Theory]
    [InlineData(false, 1, 0, 10, 10)]
    [InlineData(true, -1, 0, 10, 10)]
    [InlineData(true, 0, 0, 10, 10)]
    [InlineData(true, 1, 10, 10, 10)]
    [InlineData(true, 1, 0, 10, 101)]
    public void Expired_inactive_exhausted_or_invalid_coupon_is_rejected(bool active, int days, int used, int limit, int percentage)
    {
        var coupon = new Coupon { IsActive = active, ValidUntilUtc = Now.AddDays(days), UsedCount = used, UsageLimit = limit, Percentage = percentage };
        Assert.NotNull(coupon.Validate(Now));
    }
}
