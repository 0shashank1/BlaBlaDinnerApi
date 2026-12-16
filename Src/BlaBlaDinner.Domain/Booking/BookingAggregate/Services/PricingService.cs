using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.Services;

/// <summary>Platform rates snapshotted into every quote and bill.</summary>
public sealed record PricingConfiguration(decimal PlatformFeeRate, decimal TaxRate);

/// <summary>Stateless quote: no data is stored and the preview equals the bill at the same version.</summary>
public sealed record PriceQuote(PriceBreakdown Breakdown, int AvailableSlots, DateTime ValidUntilUtc);

public sealed record PriceBreakdown(
    Money Subtotal,
    Money PlatformFee,
    Money Tax,
    Money Total,
    IReadOnlyList<BillLine> Lines);

/// <summary>
/// The same deterministic algorithm produces both Quote and Bill (§6.8). All amounts are minor
/// units; fee and tax use HALF_UP per line.
/// </summary>
public static class PricingService
{
    public const int DefaultQuoteValidityMinutes = 15;

    public static ErrorOr<PriceQuote> Quote(
        DinnerOffer offer, int slots, PricingConfiguration config, DateTime utcNow)
    {
        var slotsResult = EnsureSlots(offer, slots);
        if (slotsResult.IsError)
        {
            return slotsResult.Errors;
        }

        var breakdown = Calculate(offer.PricePerSlot, offer.PricingVersion, slots, config);
        if (breakdown.IsError)
        {
            return breakdown.Errors;
        }

        return new PriceQuote(
            breakdown.Value,
            offer.AvailableSlots,
            utcNow.AddMinutes(DefaultQuoteValidityMinutes));
    }

    public static ErrorOr<PriceBreakdown> Calculate(
        Money pricePerSlot, int pricingVersion, int slots, PricingConfiguration config)
    {
        if (slots < 1)
        {
            return Errors.Booking.Invalid("Slot count", "Slot count must be at least 1.");
        }

        var basis = PriceBasis.Create(pricePerSlot, pricingVersion, config.PlatformFeeRate, config.TaxRate);
        if (basis.IsError)
        {
            return basis.Errors;
        }

        return Calculate(basis.Value, slots);
    }

    internal static ErrorOr<PriceBreakdown> Calculate(PriceBasis basis, int slots)
    {
        var currency = basis.PricePerSlot.Currency;

        var subtotal = basis.PricePerSlot.Multiply(slots);
        if (subtotal.IsError)
        {
            return subtotal.Errors;
        }

        var platformFee = Money.Create(
            RoundHalfUp(subtotal.Value.Amount * basis.PlatformFeeRate), currency);
        if (platformFee.IsError)
        {
            return platformFee.Errors;
        }

        var tax = Money.Create(RoundHalfUp(subtotal.Value.Amount * basis.TaxRate), currency);
        if (tax.IsError)
        {
            return tax.Errors;
        }

        var subtotalPlusFee = subtotal.Value.Add(platformFee.Value);
        if (subtotalPlusFee.IsError)
        {
            return subtotalPlusFee.Errors;
        }

        var total = subtotalPlusFee.Value.Add(tax.Value);
        if (total.IsError)
        {
            return total.Errors;
        }

        var lines = new List<BillLine>();

        var seatLine = BillLine.Create(
            BillLineCode.Seat,
            $"Dinner seats x {slots}",
            slots,
            basis.PricePerSlot.Amount,
            null,
            subtotal.Value.Amount);
        if (seatLine.IsError)
        {
            return seatLine.Errors;
        }

        lines.Add(seatLine.Value);

        var feeLine = BillLine.Create(
            BillLineCode.PlatformFee,
            $"Platform fee ({Percent(basis.PlatformFeeRate)})",
            1,
            null,
            basis.PlatformFeeRate,
            platformFee.Value.Amount);
        if (feeLine.IsError)
        {
            return feeLine.Errors;
        }

        lines.Add(feeLine.Value);

        var taxLine = BillLine.Create(
            BillLineCode.Tax,
            $"Tax ({Percent(basis.TaxRate)})",
            1,
            null,
            basis.TaxRate,
            tax.Value.Amount);
        if (taxLine.IsError)
        {
            return taxLine.Errors;
        }

        lines.Add(taxLine.Value);

        return new PriceBreakdown(subtotal.Value, platformFee.Value, tax.Value, total.Value, lines);
    }

    private static string Percent(decimal rate) =>
        $"{decimal.Round(rate * 100, 2).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%";

    private static int RoundHalfUp(decimal value) =>
        decimal.ToInt32(decimal.Round(value, 0, MidpointRounding.AwayFromZero));

    private static ErrorOr<Success> EnsureSlots(DinnerOffer offer, int slots)
    {
        if (slots < offer.MinSlots || slots > offer.MaxSlots || slots > offer.AvailableSlots)
        {
            return Errors.Booking.SlotOutOfRange;
        }

        return Result.Success;
    }
}
