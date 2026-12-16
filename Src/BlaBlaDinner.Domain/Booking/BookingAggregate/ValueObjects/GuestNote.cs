using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

public sealed class GuestNote : ValueObject
{
    public const int MaxLength = 1000;

    private GuestNote(string value) => Value = value;

    public string Value { get; }

    public static ErrorOr<GuestNote> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Errors.Booking.Required("Guest note");
        }

        value = value.Trim();
        if (value.Length > MaxLength)
        {
            return Errors.Booking.Invalid("Guest note", $"Guest note cannot exceed {MaxLength} characters.");
        }

        return new GuestNote(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static GuestNote Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
