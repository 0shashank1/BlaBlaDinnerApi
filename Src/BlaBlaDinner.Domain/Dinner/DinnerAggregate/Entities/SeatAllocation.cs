using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.Entities;

/// <summary>
/// Local record of slots held for a bookingId. It is not a Booking — the Booking context owns
/// the lifecycle, payments and bill; Dinner owns only the inventory (I-DIN-1/I-DIN-2).
/// </summary>
public sealed class SeatAllocation : Entity<AllocationId>
{
    public BookingId BookingId { get; } = default!;
    public GuestId GuestId { get; } = default!;
    public int Slots { get; }
    public AllocationStatus Status { get; private set; } = default!;
    public DateTime ReservedAtUtc { get; }
    public DateTime? ReleasedAtUtc { get; private set; }

    private SeatAllocation() { }

    private SeatAllocation(
        AllocationId id,
        BookingId bookingId,
        GuestId guestId,
        int slots,
        AllocationStatus status,
        DateTime reservedAtUtc,
        DateTime? releasedAtUtc) : base(id)
    {
        BookingId = bookingId;
        GuestId = guestId;
        Slots = slots;
        Status = status;
        ReservedAtUtc = reservedAtUtc;
        ReleasedAtUtc = releasedAtUtc;
    }

    public static SeatAllocation Reserve(
        BookingId bookingId,
        GuestId guestId,
        int slots,
        DateTime utcNow) =>
        new(AllocationId.CreateUnique(), bookingId, guestId, slots,
            AllocationStatus.Reserved, utcNow, null);

    public static SeatAllocation Rehydrate(
        AllocationId id,
        BookingId bookingId,
        GuestId guestId,
        int slots,
        AllocationStatus status,
        DateTime reservedAtUtc,
        DateTime? releasedAtUtc) =>
        new(id, bookingId, guestId, slots, status, reservedAtUtc, releasedAtUtc);

    public bool IsReserved => Status == AllocationStatus.Reserved;

    /// <summary>Idempotent: releasing an already-released allocation is a no-op.</summary>
    public bool Release(DateTime utcNow)
    {
        if (!IsReserved)
        {
            return false;
        }

        Status = AllocationStatus.Released;
        ReleasedAtUtc = utcNow;
        return true;
    }
}
