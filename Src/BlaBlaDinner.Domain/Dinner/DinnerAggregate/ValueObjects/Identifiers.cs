using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>Dinner identity. UUID v7.</summary>
public sealed class DinnerId : ValueObject
{
    public Guid Value { get; }
    private DinnerId(Guid value) => Value = value;

    public static DinnerId CreateUnique() => new(Guid.CreateVersion7());
    public static DinnerId Create(Guid value) => value == Guid.Empty
        ? throw new ArgumentException("Dinner id cannot be empty.", nameof(value))
        : new DinnerId(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>SeatAllocation identity, local to the Dinner context.</summary>
public sealed class AllocationId : ValueObject
{
    public Guid Value { get; }
    private AllocationId(Guid value) => Value = value;

    public static AllocationId CreateUnique() => new(Guid.CreateVersion7());
    public static AllocationId Create(Guid value) => value == Guid.Empty
        ? throw new ArgumentException("Allocation id cannot be empty.", nameof(value))
        : new AllocationId(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>Local typed reference to the host (the 1:1 shared key from IAM).</summary>
public sealed class HostId : ValueObject
{
    public Guid Value { get; }
    private HostId(Guid value) => Value = value;

    public static HostId Create(Guid userId) => userId == Guid.Empty
        ? throw new ArgumentException("Host id cannot be empty.", nameof(userId))
        : new HostId(userId);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}

/// <summary>Local typed reference to the Booking aggregate (by identity only).</summary>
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

/// <summary>Local typed reference to the guest (the 1:1 shared key from IAM).</summary>
public sealed class GuestId : ValueObject
{
    public Guid Value { get; }
    private GuestId(Guid value) => Value = value;

    public static GuestId Create(Guid userId) => userId == Guid.Empty
        ? throw new ArgumentException("Guest id cannot be empty.", nameof(userId))
        : new GuestId(userId);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value.ToString();
}
