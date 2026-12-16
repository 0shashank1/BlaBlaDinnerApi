using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Errors;
using ErrorOr;

namespace BlaBlaDinner.Domain.Booking.BookingAggregate.Services;

/// <summary>I-BKG-1/5/6/8: guards evaluated against the possibly stale DinnerOffer.</summary>
public static class BookingEligibilityPolicy
{
    public static ErrorOr<Success> EnsureRequestable(
        DinnerOffer offer, GuestId guestId, int slots, DateTime utcNow)
    {
        if (GuestIsHost(offer, guestId))
        {
            return Errors.Booking.OwnDinner;
        }

        if (offer.Status != "PUBLISHED")
        {
            return Errors.Booking.DinnerNotBookable;
        }

        if (utcNow >= offer.BookingClosesAtUtc)
        {
            return Errors.Booking.BookingClosed;
        }

        if (slots < 1 || slots < offer.MinSlots || slots > offer.MaxSlots)
        {
            return Errors.Booking.Invalid(
                "Slot count", $"Slots must be within {offer.MinSlots}..{offer.MaxSlots}.");
        }

        if (slots > offer.AvailableSlots)
        {
            return Errors.Booking.SoldOut;
        }

        return Result.Success;
    }

    private static bool GuestIsHost(DinnerOffer offer, GuestId guestId) =>
        offer.HostId.Value == guestId.Value;
}
