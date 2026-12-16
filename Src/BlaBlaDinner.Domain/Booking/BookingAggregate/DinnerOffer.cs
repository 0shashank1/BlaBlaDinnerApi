using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.ValueObjects;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate;

/// <summary>
/// Local read-model replica fed by Dinner events (P04). It is a DTO, not an aggregate: it may be
/// stale, so the Dinner re-validates status and pricingVersion in reserveSeats.
/// </summary>
public sealed class DinnerOffer
{
    public DinnerOffer(
        DinnerId dinnerId,
        HostId hostId,
        MenuId menuId,
        string status,
        Money pricePerSlot,
        int pricingVersion,
        int minSlots,
        int maxSlots,
        int availableSlots,
        string bookingMode,
        string cancellationPolicyType,
        int freeCancellationHoursBeforeStart,
        DateTime startAtUtc,
        string timeZone,
        DateTime bookingClosesAtUtc)
    {
        DinnerId = dinnerId;
        HostId = hostId;
        MenuId = menuId;
        Status = status;
        PricePerSlot = pricePerSlot;
        PricingVersion = pricingVersion;
        MinSlots = minSlots;
        MaxSlots = maxSlots;
        AvailableSlots = availableSlots;
        BookingMode = bookingMode;
        CancellationPolicyType = cancellationPolicyType;
        FreeCancellationHoursBeforeStart = freeCancellationHoursBeforeStart;
        StartAtUtc = startAtUtc;
        TimeZone = timeZone;
        BookingClosesAtUtc = bookingClosesAtUtc;
    }

    public DinnerId DinnerId { get; }
    public HostId HostId { get; }
    public MenuId MenuId { get; }
    public string Status { get; }
    public Money PricePerSlot { get; }
    public int PricingVersion { get; }
    public int MinSlots { get; }
    public int MaxSlots { get; }
    public int AvailableSlots { get; }
    public string BookingMode { get; }
    public string CancellationPolicyType { get; }
    public int FreeCancellationHoursBeforeStart { get; }
    public DateTime StartAtUtc { get; }
    public string TimeZone { get; }
    public DateTime BookingClosesAtUtc { get; }
}
