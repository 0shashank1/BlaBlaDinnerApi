using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Reviews.Shared;

/// <summary>
/// Identity-only references to aggregates in other contexts. The Reviews context never imports
/// Booking, Dinner, Menu or Profiles — it stores their UUIDs behind local typed wrappers.
/// </summary>
public sealed class BookingId : ValueObject
{
    public Guid Value { get; }
    private BookingId(Guid value) => Value = value;

    public static ErrorOr<BookingId> Create(Guid value) => value == Guid.Empty
        ? Errors.Review.Invalid("Booking id", "Booking id cannot be empty.")
        : new BookingId(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static BookingId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class DinnerId : ValueObject
{
    public Guid Value { get; }
    private DinnerId(Guid value) => Value = value;

    public static ErrorOr<DinnerId> Create(Guid value) => value == Guid.Empty
        ? Errors.Review.Invalid("Dinner id", "Dinner id cannot be empty.")
        : new DinnerId(value);

    public static DinnerId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class HostId : ValueObject
{
    public Guid Value { get; }
    private HostId(Guid value) => Value = value;

    public static ErrorOr<HostId> Create(Guid value) => value == Guid.Empty
        ? Errors.Review.Invalid("Host id", "Host id cannot be empty.")
        : new HostId(value);

    public static HostId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class GuestId : ValueObject
{
    public Guid Value { get; }
    private GuestId(Guid value) => Value = value;

    public static ErrorOr<GuestId> Create(Guid value) => value == Guid.Empty
        ? Errors.Review.Invalid("Guest id", "Guest id cannot be empty.")
        : new GuestId(value);

    public static GuestId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class MenuId : ValueObject
{
    public Guid Value { get; }
    private MenuId(Guid value) => Value = value;

    public static ErrorOr<MenuId> Create(Guid value) => value == Guid.Empty
        ? Errors.Review.Invalid("Menu id", "Menu id cannot be empty.")
        : new MenuId(value);

    public static MenuId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

public sealed class ReviewId : ValueObject
{
    public Guid Value { get; }
    private ReviewId(Guid value) => Value = value;

    public static ReviewId CreateUnique() => new(Guid.CreateVersion7());

    public static ErrorOr<ReviewId> Create(Guid value) => value == Guid.Empty
        ? Errors.Review.Invalid("Review id", "Review id cannot be empty.")
        : new ReviewId(value);

    public static ReviewId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}
