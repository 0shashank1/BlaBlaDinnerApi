using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.Services;

/// <summary>Creates the immutable Bill snapshot from the same breakdown used for quotes.</summary>
public static class BillFactory
{
    public static ErrorOr<Bill> Create(
        BillId id,
        DinnerOffer offer,
        int slots,
        PricingConfiguration config,
        DateTime calculatedAtUtc)
    {
        var basis = PriceBasis.Create(
            offer.PricePerSlot, offer.PricingVersion, config.PlatformFeeRate, config.TaxRate);
        if (basis.IsError)
        {
            return basis.Errors;
        }

        var breakdown = PricingService.Calculate(basis.Value, slots);
        if (breakdown.IsError)
        {
            return breakdown.Errors;
        }

        return Bill.Create(
            id,
            offer.PricePerSlot.Currency,
            basis.Value,
            breakdown.Value.Lines,
            breakdown.Value.Subtotal,
            breakdown.Value.PlatformFee,
            breakdown.Value.Tax,
            calculatedAtUtc);
    }
}
