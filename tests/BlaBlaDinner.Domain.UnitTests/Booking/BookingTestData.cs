using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Entities;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BookingAggregate = BlaBlaDinner.Domain.Booking.BookingAggregate.Booking;

namespace BlaBlaDinner.Domain.UnitTests.Booking;

internal static class BookingTestData
{
    public static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    public static PricingConfiguration Config => new(0.05m, 0.18m);

    public static DinnerOffer CreateOffer(
        Guid? hostId = null,
        Guid? dinnerId = null,
        string status = "PUBLISHED",
        int priceAmount = 1500,
        string currency = "INR",
        int pricingVersion = 1,
        int minSlots = 1,
        int maxSlots = 4,
        int availableSlots = 5,
        string bookingMode = "INSTANT",
        string cancellationPolicyType = "MODERATE",
        int freeCancellationHoursBeforeStart = 24,
        DateTime? startAtUtc = null,
        DateTime? bookingClosesAtUtc = null)
    {
        var start = startAtUtc ?? Now.AddDays(2);
        return new DinnerOffer(
            DinnerId.Create(dinnerId ?? Guid.NewGuid()).Value,
            HostId.Create(hostId ?? Guid.NewGuid()).Value,
            MenuId.Create(Guid.NewGuid()).Value,
            status,
            Money.Create(priceAmount, currency).Value,
            pricingVersion,
            minSlots,
            maxSlots,
            availableSlots,
            bookingMode,
            cancellationPolicyType,
            freeCancellationHoursBeforeStart,
            start,
            "Asia/Kolkata",
            bookingClosesAtUtc ?? start.AddHours(-1));
    }

    public static Bill CreateBill(DinnerOffer offer, int slots) =>
        BillFactory.Create(BillId.CreateUnique(), offer, slots, Config, Now).Value;

    public static BookingAggregate CreateRequestedBooking(
        out DinnerOffer offer,
        out Guid guestId,
        int slots = 2,
        string bookingMode = "INSTANT")
    {
        offer = CreateOffer(bookingMode: bookingMode);
        guestId = Guid.NewGuid();
        return CreateRequestedBooking(offer, guestId, slots);
    }

    public static BookingAggregate CreateRequestedBooking(
        DinnerOffer offer,
        Guid guestId,
        int slots = 2,
        IEnumerable<Attendee>? attendees = null,
        GuestNote? note = null)
    {
        attendees ??= new[]
        {
            Attendee.Create(AttendeeId.CreateUnique(), "Guest", null, isPrimary: true).Value
        };

        var result = BookingAggregate.Request(
            BookingId.CreateUnique(),
            offer,
            GuestId.Create(guestId).Value,
            SlotCount.Create(slots).Value,
            attendees,
            note,
            CreateBill(offer, slots),
            Now);

        Assert.False(result.IsError);
        return result.Value;
    }
}
