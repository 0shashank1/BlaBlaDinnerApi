using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

/// <summary>Rates snapshotted into a bill. Amounts are always minor units.</summary>
public sealed class PriceBasis : ValueObject
{
    private PriceBasis() => PricePerSlot = default!;

    private PriceBasis(Money pricePerSlot, int pricingVersion, decimal platformFeeRate, decimal taxRate)
    {
        PricePerSlot = pricePerSlot;
        PricingVersion = pricingVersion;
        PlatformFeeRate = platformFeeRate;
        TaxRate = taxRate;
    }

    public Money PricePerSlot { get; }
    public int PricingVersion { get; }
    public decimal PlatformFeeRate { get; }
    public decimal TaxRate { get; }

    public static ErrorOr<PriceBasis> Create(
        Money pricePerSlot, int pricingVersion, decimal platformFeeRate, decimal taxRate)
    {
        if (pricingVersion < 1)
        {
            return Errors.Booking.PriceBasisInvalid("Pricing version", "Pricing version must be at least 1.");
        }

        if (platformFeeRate < 0 || platformFeeRate > 1)
        {
            return Errors.Booking.PriceBasisInvalid(
                "Platform fee rate",
                "Platform fee rate must be between 0 and 1.");
        }

        if (taxRate < 0 || taxRate > 1)
        {
            return Errors.Booking.PriceBasisInvalid("Tax rate", "Tax rate must be between 0 and 1.");
        }

        return new PriceBasis(pricePerSlot, pricingVersion, platformFeeRate, taxRate);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return PricePerSlot;
        yield return PricingVersion;
        yield return decimal.Round(PlatformFeeRate, 5);
        yield return decimal.Round(TaxRate, 5);
    }
}
