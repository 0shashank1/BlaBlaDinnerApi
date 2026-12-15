using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Common.ValueObjects;

public sealed class Price : ValueObject
{
    public decimal Value { get; }

    public string Currency { get; }


    private Price(string currency, decimal value)
    {
        Currency = currency;
        Value = value;

    }

    public static Price CreatePrice(decimal price, string currency)
    {
        return new Price(currency, price);
    }


    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
        yield return Currency;
    }
}
