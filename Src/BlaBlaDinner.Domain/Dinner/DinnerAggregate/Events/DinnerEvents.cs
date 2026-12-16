using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.Events;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.Events;

public sealed record DinnerDrafted : DomainEvent
{
    public DinnerDrafted(Guid dinnerId, Guid hostId, string title, Guid menuId, DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        HostId = hostId;
        Title = title;
        MenuId = menuId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid HostId { get; init; }
    public string Title { get; init; }
    public Guid MenuId { get; init; }
}

public sealed record DinnerVenueSet : DomainEvent
{
    public DinnerVenueSet(Guid dinnerId, string locality, int radiusMeters, DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        Locality = locality;
        RadiusMeters = radiusMeters;
        OccurredAtUtc = occurredAtUtc;
    }

    // Deliberately no exact address or exact point — privacy boundary.
    public string Locality { get; init; }
    public int RadiusMeters { get; init; }
}

public sealed record DinnerScheduleSet : DomainEvent
{
    public DinnerScheduleSet(
        Guid dinnerId,
        DateTime startAtUtc,
        DateTime endAtUtc,
        string timeZone,
        DateTime bookingClosesAtUtc,
        DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        StartAtUtc = startAtUtc;
        EndAtUtc = endAtUtc;
        TimeZone = timeZone;
        BookingClosesAtUtc = bookingClosesAtUtc;
        OccurredAtUtc = occurredAtUtc;
    }

    public DateTime StartAtUtc { get; init; }
    public DateTime EndAtUtc { get; init; }
    public string TimeZone { get; init; }
    public DateTime BookingClosesAtUtc { get; init; }
}

public sealed record DinnerCapacityAndPriceSet : DomainEvent
{
    public DinnerCapacityAndPriceSet(
        Guid dinnerId,
        int totalSlots,
        int minSlotsPerBooking,
        int maxSlotsPerBooking,
        int priceAmount,
        string currency,
        int pricingVersion,
        DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        TotalSlots = totalSlots;
        MinSlotsPerBooking = minSlotsPerBooking;
        MaxSlotsPerBooking = maxSlotsPerBooking;
        PriceAmount = priceAmount;
        Currency = currency;
        PricingVersion = pricingVersion;
        OccurredAtUtc = occurredAtUtc;
    }

    public int TotalSlots { get; init; }
    public int MinSlotsPerBooking { get; init; }
    public int MaxSlotsPerBooking { get; init; }
    public int PriceAmount { get; init; }
    public string Currency { get; init; }
    public int PricingVersion { get; init; }
}

public sealed record DinnerPoliciesSet : DomainEvent
{
    public DinnerPoliciesSet(Guid dinnerId, string bookingMode, string cancellationType, DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        BookingMode = bookingMode;
        CancellationType = cancellationType;
        OccurredAtUtc = occurredAtUtc;
    }

    public string BookingMode { get; init; }
    public string CancellationType { get; init; }
}

/// <summary>Full public projection for Discovery/Booking. Never contains the exact address.</summary>
public sealed record DinnerPublished : DomainEvent
{
    public DinnerPublished(
        Guid dinnerId,
        Guid hostId,
        Guid menuId,
        string title,
        string locality,
        double approximateLatitude,
        double approximateLongitude,
        int radiusMeters,
        DateTime startAtUtc,
        DateTime endAtUtc,
        string timeZone,
        int totalSlots,
        int availableSlots,
        int priceAmount,
        string currency,
        int pricingVersion,
        string bookingMode,
        string cancellationType,
        DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        HostId = hostId;
        MenuId = menuId;
        Title = title;
        Locality = locality;
        ApproximateLatitude = approximateLatitude;
        ApproximateLongitude = approximateLongitude;
        RadiusMeters = radiusMeters;
        StartAtUtc = startAtUtc;
        EndAtUtc = endAtUtc;
        TimeZone = timeZone;
        TotalSlots = totalSlots;
        AvailableSlots = availableSlots;
        PriceAmount = priceAmount;
        Currency = currency;
        PricingVersion = pricingVersion;
        BookingMode = bookingMode;
        CancellationType = cancellationType;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid HostId { get; init; }
    public Guid MenuId { get; init; }
    public string Title { get; init; }
    public string Locality { get; init; }
    public double ApproximateLatitude { get; init; }
    public double ApproximateLongitude { get; init; }
    public int RadiusMeters { get; init; }
    public DateTime StartAtUtc { get; init; }
    public DateTime EndAtUtc { get; init; }
    public string TimeZone { get; init; }
    public int TotalSlots { get; init; }
    public int AvailableSlots { get; init; }
    public int PriceAmount { get; init; }
    public string Currency { get; init; }
    public int PricingVersion { get; init; }
    public string BookingMode { get; init; }
    public string CancellationType { get; init; }
}

public sealed record DinnerDetailsChanged : DomainEvent
{
    public DinnerDetailsChanged(
        Guid dinnerId,
        string title,
        string description,
        int totalSlots,
        int pricingVersion,
        DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        Title = title;
        Description = description;
        TotalSlots = totalSlots;
        PricingVersion = pricingVersion;
        OccurredAtUtc = occurredAtUtc;
    }

    public string Title { get; init; }
    public string Description { get; init; }
    public int TotalSlots { get; init; }
    public int PricingVersion { get; init; }
}

public sealed record DinnerBookingClosed : DomainEvent
{
    public DinnerBookingClosed(Guid dinnerId, DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        OccurredAtUtc = occurredAtUtc;
    }
}

public sealed record DinnerBookingReopened : DomainEvent
{
    public DinnerBookingReopened(Guid dinnerId, DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        OccurredAtUtc = occurredAtUtc;
    }
}

public sealed record SeatsReserved : DomainEvent
{
    public SeatsReserved(
        Guid dinnerId,
        Guid bookingId,
        Guid guestId,
        int slots,
        int availableSlots,
        int pricingVersion,
        string bookingMode,
        DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        BookingId = bookingId;
        GuestId = guestId;
        Slots = slots;
        AvailableSlots = availableSlots;
        PricingVersion = pricingVersion;
        BookingMode = bookingMode;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid BookingId { get; init; }
    public Guid GuestId { get; init; }
    public int Slots { get; init; }
    public int AvailableSlots { get; init; }
    public int PricingVersion { get; init; }
    public string BookingMode { get; init; }
}

public sealed record SeatsReservationRejected : DomainEvent
{
    public SeatsReservationRejected(
        Guid dinnerId,
        Guid bookingId,
        ReservationRejectionReason reason,
        DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        BookingId = bookingId;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid BookingId { get; init; }
    public ReservationRejectionReason Reason { get; init; }
}

public sealed record SeatsReleased : DomainEvent
{
    public SeatsReleased(Guid dinnerId, Guid bookingId, int slots, int availableSlots, DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        BookingId = bookingId;
        Slots = slots;
        AvailableSlots = availableSlots;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid BookingId { get; init; }
    public int Slots { get; init; }
    public int AvailableSlots { get; init; }
}

public sealed record DinnerCancelled : DomainEvent
{
    public DinnerCancelled(Guid dinnerId, string reason, DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public string Reason { get; init; }
}

public sealed record DinnerCompleted : DomainEvent
{
    public DinnerCompleted(Guid dinnerId, DateTime completedAtUtc, DateTime occurredAtUtc)
    {
        AggregateId = dinnerId;
        CompletedAtUtc = completedAtUtc;
        OccurredAtUtc = occurredAtUtc;
    }

    public DateTime CompletedAtUtc { get; init; }
}
