using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>Dinner identity. UUID v7.</summary>
public sealed class DinnerId : ValueObject
{
    public Guid Value { get; }
    private DinnerId(Guid value) => Value = value;

    public static DinnerId CreateUnique() => new(Guid.CreateVersion7());

    public static ErrorOr<DinnerId> Create(Guid value) => value == Guid.Empty
        ? Errors.Dinner.Invalid("Dinner id", "Id cannot be empty.")
        : new DinnerId(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static DinnerId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>SeatAllocation identity, local to the Dinner context.</summary>
public sealed class AllocationId : ValueObject
{
    public Guid Value { get; }
    private AllocationId(Guid value) => Value = value;

    public static AllocationId CreateUnique() => new(Guid.CreateVersion7());

    public static ErrorOr<AllocationId> Create(Guid value) => value == Guid.Empty
        ? Errors.Dinner.Invalid("Allocation id", "Id cannot be empty.")
        : new AllocationId(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static AllocationId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>Local typed reference to the host (the 1:1 shared key from IAM).</summary>
public sealed class HostId : ValueObject
{
    public Guid Value { get; }
    private HostId(Guid value) => Value = value;

    public static ErrorOr<HostId> Create(Guid userId) => userId == Guid.Empty
        ? Errors.Dinner.Invalid("Host id", "Id cannot be empty.")
        : new HostId(userId);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static HostId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>Local typed reference to the Booking aggregate (by identity only).</summary>
public sealed class BookingId : ValueObject
{
    public Guid Value { get; }
    private BookingId(Guid value) => Value = value;

    public static ErrorOr<BookingId> Create(Guid value) => value == Guid.Empty
        ? Errors.Dinner.Invalid("Booking id", "Id cannot be empty.")
        : new BookingId(value);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static BookingId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>Local typed reference to the guest (the 1:1 shared key from IAM).</summary>
public sealed class GuestId : ValueObject
{
    public Guid Value { get; }
    private GuestId(Guid value) => Value = value;

    public static ErrorOr<GuestId> Create(Guid userId) => userId == Guid.Empty
        ? Errors.Dinner.Invalid("Guest id", "Id cannot be empty.")
        : new GuestId(userId);

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static GuestId Rehydrate(Guid value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}
