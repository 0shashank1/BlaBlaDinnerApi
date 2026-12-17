using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Dinner;

public class PricingTests
{
    [Fact]
    public void Create_SetsVersionToOne()
    {
        var price = Money.Create(1500, "INR").Value;

        var pricing = Pricing.Create(price);

        Assert.Equal(1, pricing.PricingVersion);
        Assert.Equal(price, pricing.PricePerSlot);
    }

    [Fact]
    public void ChangePrice_WhenAmountChanges_BumpsVersion()
    {
        var pricing = Pricing.Create(Money.Create(1500, "INR").Value);

        var result = pricing.ChangePrice(Money.Create(1800, "INR").Value);

        Assert.False(result.IsError);
        Assert.Equal(2, result.Value.PricingVersion);
        Assert.Equal(1800, result.Value.PricePerSlot.Amount);
    }

    [Fact]
    public void ChangePrice_WhenPriceUnchanged_ReturnsSameInstanceWithSameVersion()
    {
        var pricing = Pricing.Create(Money.Create(1500, "INR").Value);

        var result = pricing.ChangePrice(Money.Create(1500, "INR").Value);

        Assert.False(result.IsError);
        Assert.Same(pricing, result.Value);
        Assert.Equal(1, result.Value.PricingVersion);
    }

    [Fact]
    public void ChangePrice_WhenCurrencyChanges_ReturnsError()
    {
        var pricing = Pricing.Create(Money.Create(1500, "INR").Value);

        var result = pricing.ChangePrice(Money.Create(20, "USD").Value);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.PriceCurrencyChanged", result.FirstError.Code);
    }

    [Fact]
    public void Rehydrate_WithInvalidVersion_ReturnsError()
    {
        var price = Money.Create(1500, "INR").Value;

        var result = Pricing.Rehydrate(price, 0);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.Invalid", result.FirstError.Code);
    }
}
