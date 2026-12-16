using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

/// <summary>Booking identity, UUID v7.</summary>
public sealed class BookingId : ValueObject
{
    public Guid Value { get; }
    private BookingId(Guid value) => Value = value;

    public static BookingId CreateUnique() => new(Guid.CreateVersion7());
    public static ErrorOr<BookingId> Create(Guid value) => value == Guid.Empty
        ? Errors.Booking.Invalid("Booking id", "Id cannot be empty.")
        : new BookingId(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static BookingId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>Attendee identity, local to the Booking context.</summary>
public sealed class AttendeeId : ValueObject
{
    public Guid Value { get; }
    private AttendeeId(Guid value) => Value = value;

    public static AttendeeId CreateUnique() => new(Guid.CreateVersion7());
    public static ErrorOr<AttendeeId> Create(Guid value) => value == Guid.Empty
        ? Errors.Booking.Invalid("Attendee id", "Id cannot be empty.")
        : new AttendeeId(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static AttendeeId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>Identity of an immutable bill snapshot.</summary>
public sealed class BillId : ValueObject
{
    public Guid Value { get; }
    private BillId(Guid value) => Value = value;

    public static BillId CreateUnique() => new(Guid.CreateVersion7());
    public static ErrorOr<BillId> Create(Guid value) => value == Guid.Empty
        ? Errors.Booking.Invalid("Bill id", "Id cannot be empty.")
        : new BillId(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static BillId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>Local typed reference to the Dinner aggregate (identity only).</summary>
public sealed class DinnerId : ValueObject
{
    public Guid Value { get; }
    private DinnerId(Guid value) => Value = value;

    public static ErrorOr<DinnerId> Create(Guid value) => value == Guid.Empty
        ? Errors.Booking.Invalid("Dinner id", "Id cannot be empty.")
        : new DinnerId(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static DinnerId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>Local typed reference to the host (shared key from IAM).</summary>
public sealed class HostId : ValueObject
{
    public Guid Value { get; }
    private HostId(Guid value) => Value = value;

    public static ErrorOr<HostId> Create(Guid value) => value == Guid.Empty
        ? Errors.Booking.Invalid("Host id", "Id cannot be empty.")
        : new HostId(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static HostId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>Local typed reference to the guest (shared key from IAM).</summary>
public sealed class GuestId : ValueObject
{
    public Guid Value { get; }
    private GuestId(Guid value) => Value = value;

    public static ErrorOr<GuestId> Create(Guid value) => value == Guid.Empty
        ? Errors.Booking.Invalid("Guest id", "Id cannot be empty.")
        : new GuestId(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static GuestId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>Local typed reference to the Menu aggregate (identity only).</summary>
public sealed class MenuId : ValueObject
{
    public Guid Value { get; }
    private MenuId(Guid value) => Value = value;

    public static ErrorOr<MenuId> Create(Guid value) => value == Guid.Empty
        ? Errors.Booking.Invalid("Menu id", "Id cannot be empty.")
        : new MenuId(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static MenuId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}
