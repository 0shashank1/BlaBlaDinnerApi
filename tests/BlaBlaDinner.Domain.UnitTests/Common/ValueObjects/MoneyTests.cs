using BlaBlaDinner.Domain.Common.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Common.ValueObjects;

public class MoneyTests
{
    [Fact]
    public void Create_WithValidAmountAndCurrency_ReturnsMoney()
    {
        var result = Money.Create(2500, "inr");

        Assert.False(result.IsError);
        Assert.Equal(2500, result.Value.Amount);
        Assert.Equal("INR", result.Value.Currency);
    }

    [Fact]
    public void Create_WithNegativeAmount_ReturnsError()
    {
        var result = Money.Create(-1, "INR");

        Assert.True(result.IsError);
        Assert.Equal("Common.MoneyAmount", result.FirstError.Code);
    }

    [Fact]
    public void Create_WithInvalidCurrency_ReturnsError()
    {
        var result = Money.Create(100, "IN");

        Assert.True(result.IsError);
        Assert.Equal("Common.MoneyCurrency", result.FirstError.Code);
    }

    [Fact]
    public void Add_SameCurrency_ReturnsSum()
    {
        var a = Money.Create(100, "USD").Value;
        var b = Money.Create(50, "USD").Value;

        var result = a.Add(b);

        Assert.False(result.IsError);
        Assert.Equal(150, result.Value.Amount);
        Assert.Equal("USD", result.Value.Currency);
    }

    [Fact]
    public void Add_DifferentCurrency_ReturnsConflict()
    {
        var a = Money.Create(100, "USD").Value;
        var b = Money.Create(50, "EUR").Value;

        var result = a.Add(b);

        Assert.True(result.IsError);
        Assert.Equal("Common.MoneyCurrencyMismatch", result.FirstError.Code);
    }

    [Fact]
    public void Multiply_ReturnsScaledAmount()
    {
        var money = Money.Create(250, "INR").Value;

        var result = money.Multiply(3);

        Assert.False(result.IsError);
        Assert.Equal(750, result.Value.Amount);
    }
}
