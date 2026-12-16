using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

/// <summary>
/// Immutable price snapshot inside Booking (I-BKG-3). The only mutation allowed after creation is
/// adding an informational LATE_CANCELLATION_NOTE line; it never changes any amount.
/// </summary>
public sealed class Bill : ValueObject
{
    private readonly List<BillLine> _lines = [];

    private Bill() => PriceBasis = default!;

    private Bill(
        BillId id,
        string currency,
        PriceBasis priceBasis,
        IEnumerable<BillLine> lines,
        Money subtotal,
        Money platformFee,
        Money tax,
        Money total,
        PaymentMode paymentMode,
        DateTime calculatedAtUtc)
    {
        Id = id;
        Currency = currency;
        PriceBasis = priceBasis;
        _lines.AddRange(lines);
        Subtotal = subtotal;
        PlatformFee = platformFee;
        Tax = tax;
        Total = total;
        PaymentMode = paymentMode;
        CalculatedAtUtc = calculatedAtUtc;
    }

    public BillId Id { get; private set; } = default!;
    public string Currency { get; private set; } = default!;
    public PriceBasis PriceBasis { get; private set; }
    public IReadOnlyList<BillLine> Lines => _lines.AsReadOnly();
    public Money Subtotal { get; private set; } = default!;
    public Money PlatformFee { get; private set; } = default!;
    public Money Tax { get; private set; } = default!;
    public Money Total { get; private set; } = default!;
    public PaymentMode PaymentMode { get; private set; } = default!;
    public DateTime CalculatedAtUtc { get; private set; }

    public static ErrorOr<Bill> Create(
        BillId id,
        string currency,
        PriceBasis priceBasis,
        IEnumerable<BillLine> lines,
        Money subtotal,
        Money platformFee,
        Money tax,
        DateTime calculatedAtUtc)
    {
        var lineList = lines.ToList();
        if (lineList.Count == 0)
        {
            return Errors.Booking.BillLinesRequired;
        }

        if (!string.Equals(priceBasis.PricePerSlot.Currency, currency, StringComparison.Ordinal) ||
            !string.Equals(subtotal.Currency, currency, StringComparison.Ordinal) ||
            !string.Equals(platformFee.Currency, currency, StringComparison.Ordinal) ||
            !string.Equals(tax.Currency, currency, StringComparison.Ordinal))
        {
            return Errors.Booking.BillCurrencyMismatch;
        }

        var subtotalPlusFee = subtotal.Add(platformFee);
        if (subtotalPlusFee.IsError)
        {
            return subtotalPlusFee.Errors;
        }

        var totalResult = subtotalPlusFee.Value.Add(tax);
        if (totalResult.IsError)
        {
            return totalResult.Errors;
        }

        var total = totalResult.Value;
        if (!TryRequiredAmount(lineList, BillLineCode.Seat, out var seatAmount) ||
            !TryRequiredAmount(lineList, BillLineCode.PlatformFee, out var feeAmount) ||
            !TryRequiredAmount(lineList, BillLineCode.Tax, out var taxAmount) ||
            total.Amount != seatAmount + feeAmount + taxAmount)
        {
            return Errors.Booking.BillTotalMismatch;
        }

        return new Bill(
            id,
            currency,
            priceBasis,
            lineList,
            subtotal,
            platformFee,
            tax,
            total,
            PaymentMode.PayOnArrival,
            calculatedAtUtc);
    }

    /// <summary>Informational only; the offline settlement amount is unchanged (US-BKG-05).</summary>
    public ErrorOr<Success> AddLateCancellationNote(string description)
    {
        if (_lines.Any(line => line.Code == BillLineCode.LateCancellationNote))
        {
            return Result.Success;
        }

        var line = BillLine.Create(BillLineCode.LateCancellationNote, description, 1, null, null, 0);
        if (line.IsError)
        {
            return line.Errors;
        }

        _lines.Add(line.Value);
        return Result.Success;
    }

    private static bool TryRequiredAmount(
        IReadOnlyCollection<BillLine> lines,
        BillLineCode code,
        out int amount)
    {
        var matches = lines.Where(line => line.Code == code).Take(2).ToList();
        if (matches.Count == 1)
        {
            amount = matches[0].Amount;
            return true;
        }

        amount = 0;
        return false;
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Id;
        yield return Currency;
        yield return PriceBasis;
        yield return Total;
        yield return PaymentMode;
        yield return CalculatedAtUtc;
    }
}
