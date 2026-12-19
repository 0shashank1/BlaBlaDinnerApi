using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Errors;
using ErrorOr;
using DinnerAggregate = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner;

namespace BlaBlaDinner.Application.Bookings.Common;

internal static class BookingHelpers
{
    public static ErrorOr<DinnerOffer> ToOffer(DinnerAggregate dinner)
    {
        if (dinner.Schedule is null || dinner.Capacity is null || dinner.Pricing is null)
        {
            return Errors.Booking.DinnerNotBookable;
        }

        var schedule = dinner.Schedule!;
        var capacity = dinner.Capacity!;
        var pricing = dinner.Pricing!;
        return new DinnerOffer(
            DinnerId.Rehydrate(dinner.Id.Value),
            HostId.Rehydrate(dinner.HostId.Value),
            MenuId.Rehydrate(dinner.MenuRef.MenuId),
            dinner.Status.Name,
            pricing.PricePerSlot,
            pricing.PricingVersion,
            capacity.MinSlotsPerBooking,
            capacity.MaxSlotsPerBooking,
            dinner.AvailableSlots,
            dinner.BookingPolicy.Mode.Name,
            dinner.CancellationPolicy.Type.Name,
            dinner.CancellationPolicy.FreeCancellationHoursBeforeStart,
            schedule.StartAtUtc,
            schedule.TimeZone,
            schedule.BookingClosesAtUtc);
    }
}
