using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

/// <summary>
/// One line of an immutable bill. UnitAmount and Rate are mutually exclusive; all amounts are
/// minor units in the bill's single currency.
/// </summary>
public sealed class BillLine : ValueObject
{
    private BillLine(
        BillLineCode code,
        string description,
        int quantity,
        int? unitAmount,
        decimal? rate,
        int amount)
    {
        Code = code;
        Description = description;
        Quantity = quantity;
        UnitAmount = unitAmount;
        Rate = rate;
        Amount = amount;
    }

    public BillLineCode Code { get; }
    public string Description { get; }
    public int Quantity { get; }
    public int? UnitAmount { get; }
    public decimal? Rate { get; }
    public int Amount { get; }

    public static ErrorOr<BillLine> Create(
        BillLineCode code,
        string description,
        int quantity,
        int? unitAmount,
        decimal? rate,
        int amount)
    {
        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > 500)
        {
            return Errors.Booking.Invalid("Bill line description", "Description must be 1..500 characters.");
        }

        if (quantity < 1)
        {
            return Errors.Booking.Invalid("Bill line quantity", "Quantity must be at least 1.");
        }

        if (amount < 0)
        {
            return Errors.Booking.Invalid("Bill line amount", "Amount cannot be negative.");
        }

        return new BillLine(
            code,
            description.Trim(),
            quantity,
            unitAmount,
            rate,
            amount);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Code;
        yield return Description;
        yield return Quantity;
        yield return UnitAmount ?? 0;
        yield return Rate ?? 0;
        yield return Amount;
    }
}
