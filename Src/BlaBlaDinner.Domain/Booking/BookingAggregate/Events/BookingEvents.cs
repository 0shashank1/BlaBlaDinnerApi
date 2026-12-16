using BlaBlaDinner.Domain.Booking.Events;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.Events;

public sealed record BookingRequested : DomainEvent
{
    public BookingRequested(
        Guid bookingId,
        Guid dinnerId,
        Guid hostId,
        Guid guestId,
        Guid menuId,
        int slots,
        int totalMinorUnits,
        string currency,
        int pricingVersion,
        DateTime occurredAtUtc)
    {
        AggregateId = bookingId;
        DinnerId = dinnerId;
        HostId = hostId;
        GuestId = guestId;
        MenuId = menuId;
        Slots = slots;
        TotalMinorUnits = totalMinorUnits;
        Currency = currency;
        PricingVersion = pricingVersion;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid DinnerId { get; init; }
    public Guid HostId { get; init; }
    public Guid GuestId { get; init; }
    public Guid MenuId { get; init; }
    public int Slots { get; init; }
    public int TotalMinorUnits { get; init; }
    public string Currency { get; init; }
    public int PricingVersion { get; init; }
}

public sealed record BookingAwaitingApproval : DomainEvent
{
    public BookingAwaitingApproval(Guid bookingId, Guid dinnerId, DateTime expiresAtUtc, DateTime occurredAtUtc)
    {
        AggregateId = bookingId;
        DinnerId = dinnerId;
        ExpiresAtUtc = expiresAtUtc;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid DinnerId { get; init; }
    public DateTime ExpiresAtUtc { get; init; }
}

public sealed record BookingConfirmed : DomainEvent
{
    public BookingConfirmed(
        Guid bookingId, Guid dinnerId, Guid guestId, string decidedBy, DateTime occurredAtUtc)
    {
        AggregateId = bookingId;
        DinnerId = dinnerId;
        GuestId = guestId;
        DecidedBy = decidedBy;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid DinnerId { get; init; }
    public Guid GuestId { get; init; }
    public string DecidedBy { get; init; }
}

public sealed record BookingRejected : DomainEvent
{
    public BookingRejected(
        Guid bookingId, Guid dinnerId, Guid guestId, string reason, string decidedBy, DateTime occurredAtUtc)
    {
        AggregateId = bookingId;
        DinnerId = dinnerId;
        GuestId = guestId;
        Reason = reason;
        DecidedBy = decidedBy;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid DinnerId { get; init; }
    public Guid GuestId { get; init; }
    public string Reason { get; init; }
    public string DecidedBy { get; init; }
}

public sealed record BookingExpired : DomainEvent
{
    public BookingExpired(Guid bookingId, Guid dinnerId, Guid guestId, DateTime occurredAtUtc)
    {
        AggregateId = bookingId;
        DinnerId = dinnerId;
        GuestId = guestId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid DinnerId { get; init; }
    public Guid GuestId { get; init; }
}

public sealed record BookingCancelledByGuest : DomainEvent
{
    public BookingCancelledByGuest(
        Guid bookingId, Guid dinnerId, Guid guestId, bool late, DateTime occurredAtUtc)
    {
        AggregateId = bookingId;
        DinnerId = dinnerId;
        GuestId = guestId;
        Late = late;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid DinnerId { get; init; }
    public Guid GuestId { get; init; }
    public bool Late { get; init; }
}

public sealed record BookingCancelledByHost : DomainEvent
{
    public BookingCancelledByHost(
        Guid bookingId, Guid dinnerId, Guid guestId, string reason, DateTime occurredAtUtc)
    {
        AggregateId = bookingId;
        DinnerId = dinnerId;
        GuestId = guestId;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid DinnerId { get; init; }
    public Guid GuestId { get; init; }
    public string Reason { get; init; }
}

public sealed record NoShowRecorded : DomainEvent
{
    public NoShowRecorded(Guid bookingId, Guid dinnerId, Guid guestId, DateTime occurredAtUtc)
    {
        AggregateId = bookingId;
        DinnerId = dinnerId;
        GuestId = guestId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid DinnerId { get; init; }
    public Guid GuestId { get; init; }
}

public sealed record BookingCompleted : DomainEvent
{
    public BookingCompleted(
        Guid bookingId, Guid dinnerId, Guid hostId, Guid guestId, Guid menuId, DateTime occurredAtUtc)
    {
        AggregateId = bookingId;
        DinnerId = dinnerId;
        HostId = hostId;
        GuestId = guestId;
        MenuId = menuId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid DinnerId { get; init; }
    public Guid HostId { get; init; }
    public Guid GuestId { get; init; }
    public Guid MenuId { get; init; }
}

public sealed record BookingSlotsReduced : DomainEvent
{
    public BookingSlotsReduced(
        Guid bookingId,
        Guid dinnerId,
        int slots,
        int totalMinorUnits,
        string currency,
        DateTime occurredAtUtc)
    {
        AggregateId = bookingId;
        DinnerId = dinnerId;
        Slots = slots;
        TotalMinorUnits = totalMinorUnits;
        Currency = currency;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid DinnerId { get; init; }
    public int Slots { get; init; }
    public int TotalMinorUnits { get; init; }
    public string Currency { get; init; }
}
