using YapiMarket.Application.Orders;
using YapiMarket.Domain.Entities;

namespace YapiMarket.Tests;

public class OrderRulesTests
{
    [Theory]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("49999.99", true)]
    [InlineData("50000", true)]
    [InlineData("50000.01", false)]
    public void Payment_threshold_is_inclusive(string value, bool expected)
        => Assert.Equal(expected, OrderRules.PaymentSucceeds(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture)));

    [Theory]
    [InlineData(OrderStatus.Created, true)]
    [InlineData(OrderStatus.Approved, true)]
    [InlineData(OrderStatus.Preparing, true)]
    [InlineData(OrderStatus.Shipped, false)]
    [InlineData(OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Failed, false)]
    [InlineData(OrderStatus.Cancelled, false)]
    public void Cancellation_stops_before_shipping(OrderStatus status, bool expected)
        => Assert.Equal(expected, OrderRules.CanCancel(status));

    [Theory]
    [InlineData(OrderStatus.Approved, OrderStatus.Preparing, true)]
    [InlineData(OrderStatus.Preparing, OrderStatus.Shipped, true)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered, true)]
    [InlineData(OrderStatus.Created, OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Failed, OrderStatus.Approved, false)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Preparing, false)]
    public void Status_progression_cannot_skip_steps(OrderStatus from, OrderStatus to, bool expected)
        => Assert.Equal(expected, OrderRules.CanTransition(from, to));
}
