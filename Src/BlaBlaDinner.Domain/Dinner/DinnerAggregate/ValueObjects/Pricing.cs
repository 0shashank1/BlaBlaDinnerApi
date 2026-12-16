using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;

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

    public static Pricing Rehydrate(Money pricePerSlot, int pricingVersion)
    {
        if (pricingVersion < 1)
        {
            throw new ArgumentException("Pricing version must be at least 1.", nameof(pricingVersion));
        }

        return new Pricing(pricePerSlot, pricingVersion);
    }

    public Pricing ChangePrice(Money newPrice)
    {
        EnsureSameCurrency(newPrice);
        return PricePerSlot == newPrice ? this : new Pricing(newPrice, PricingVersion + 1);
    }

    private void EnsureSameCurrency(Money other)
    {
        if (!string.Equals(PricePerSlot.Currency, other.Currency, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("PRICE_CURRENCY_CHANGED: a dinner has one currency.");
        }
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return PricePerSlot;
        yield return PricingVersion;
    }
}
