using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.Shared;

/// <summary>
/// Identity-only references to aggregates in other contexts. The Reviews context never imports
/// Booking, Dinner, Menu or Profiles — it stores their UUIDs behind local typed wrappers.
/// </summary>
public sealed class BookingId : ValueObject
{
    public Guid Value { get; }
    private BookingId(Guid value) => Value = value;

    public static BookingId Create(Guid value) => value == Guid.Empty
        ? throw new ArgumentException("Booking id cannot be empty.", nameof(value))
        : new BookingId(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class DinnerId : ValueObject
{
    public Guid Value { get; }
    private DinnerId(Guid value) => Value = value;

    public static DinnerId Create(Guid value) => value == Guid.Empty
        ? throw new ArgumentException("Dinner id cannot be empty.", nameof(value))
        : new DinnerId(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class HostId : ValueObject
{
    public Guid Value { get; }
    private HostId(Guid value) => Value = value;

    public static HostId Create(Guid value) => value == Guid.Empty
        ? throw new ArgumentException("Host id cannot be empty.", nameof(value))
        : new HostId(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class GuestId : ValueObject
{
    public Guid Value { get; }
    private GuestId(Guid value) => Value = value;

    public static GuestId Create(Guid value) => value == Guid.Empty
        ? throw new ArgumentException("Guest id cannot be empty.", nameof(value))
        : new GuestId(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class MenuId : ValueObject
{
    public Guid Value { get; }
    private MenuId(Guid value) => Value = value;

    public static MenuId Create(Guid value) => value == Guid.Empty
        ? throw new ArgumentException("Menu id cannot be empty.", nameof(value))
        : new MenuId(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class ReviewId : ValueObject
{
    public Guid Value { get; }
    private ReviewId(Guid value) => Value = value;

    public static ReviewId CreateUnique() => new(Guid.CreateVersion7());
    public static ReviewId Create(Guid value) => value == Guid.Empty
        ? throw new ArgumentException("Review id cannot be empty.", nameof(value))
        : new ReviewId(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}
