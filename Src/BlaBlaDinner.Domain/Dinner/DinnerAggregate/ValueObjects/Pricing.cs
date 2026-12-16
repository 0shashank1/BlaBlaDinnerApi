using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>
/// I-DIN-9: pricingVersion starts at 1 and increments on every actual price change. Reservations
/// carry expectedPricingVersion so a stale price is rejected with PRICE_CHANGED.
/// </summary>
public sealed class Pricing : ValueObject
{
    public Money PricePerSlot { get; }
    public int PricingVersion { get; }

    private Pricing() => PricePerSlot = default!;

    private Pricing(Money pricePerSlot, int pricingVersion)
    {
        PricePerSlot = pricePerSlot;
        PricingVersion = pricingVersion;
    }

    public static Pricing Create(Money pricePerSlot) => new(pricePerSlot, 1);

    public static ErrorOr<Pricing> Rehydrate(Money pricePerSlot, int pricingVersion)
    {
        if (pricingVersion < 1)
        {
            return Errors.Dinner.Invalid("Pricing version", "Pricing version must be at least 1.");
        }

        return new Pricing(pricePerSlot, pricingVersion);
    }

    public ErrorOr<Pricing> ChangePrice(Money newPrice)
    {
        var currency = EnsureSameCurrency(newPrice);
        if (currency.IsError)
        {
            return currency.Errors;
        }

        return PricePerSlot == newPrice ? this : new Pricing(newPrice, PricingVersion + 1);
    }

    private ErrorOr<Success> EnsureSameCurrency(Money other)
    {
        if (!string.Equals(PricePerSlot.Currency, other.Currency, StringComparison.Ordinal))
        {
            return Errors.Dinner.PriceCurrencyChanged;
        }

        return Result.Success;
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return PricePerSlot;
        yield return PricingVersion;
    }
}
