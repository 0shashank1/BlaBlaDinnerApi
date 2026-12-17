using BlaBlaDinner.Domain.Booking.BookingAggregate.Entities;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Events;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using ErrorOr;
using BookingAggregate = BlaBlaDinner.Domain.Booking.BookingAggregate.Booking;

namespace BlaBlaDinner.Domain.UnitTests.Booking;

public class BookingRequestTests
{
    private static readonly DateTime Now = BookingTestData.Now;

    [Fact]
    public void Request_WithValidInputs_CreatesRequestedBookingAndEvent()
    {
        var offer = BookingTestData.CreateOffer();
        var guestId = GuestId.Create(Guid.NewGuid()).Value;
        var note = GuestNote.Create("  no peanuts  ").Value;

        var result = BookingAggregate.Request(
            BookingId.CreateUnique(),
            offer,
            guestId,
            SlotCount.Create(2).Value,
            new[] { PrimaryAttendee() },
            note,
            BookingTestData.CreateBill(offer, 2),
            Now);

        Assert.False(result.IsError);
        var booking = result.Value;
        Assert.Equal(BookingStatus.Requested, booking.Status);
        Assert.Equal(offer.DinnerId, booking.DinnerId);
        Assert.Equal(offer.HostId, booking.HostId);
        Assert.Equal(guestId, booking.GuestId);
        Assert.Equal(offer.MenuId, booking.MenuId);
        Assert.Equal(BookingMode.Instant, booking.BookingMode);
        Assert.Equal(CancellationPolicyType.Moderate, booking.CancellationPolicy.Type);
        Assert.Equal("no peanuts", booking.GuestNote!.Value);
        Assert.Equal(1, booking.Version);
        Assert.Null(booking.ApprovalDeadline);
        var evt = Assert.IsType<BookingRequested>(Assert.Single(booking.DomainEvents));
        Assert.Equal(2, evt.Slots);
        Assert.Equal(booking.Bill.Total.Amount, evt.TotalMinorUnits);
        Assert.Equal("INR", evt.Currency);
        Assert.Equal(1, evt.AggregateVersion);
    }

    [Fact]
    public void Request_WithNoAttendees_IsAllowed()
    {
        var offer = BookingTestData.CreateOffer();

        var result = Request(offer, GuestId.Create(Guid.NewGuid()).Value, 2, Array.Empty<Attendee>());

        Assert.False(result.IsError);
        Assert.Empty(result.Value.Attendees);
    }

    [Fact]
    public void Request_WhenGuestIsHost_ReturnsOwnDinner()
    {
        var hostId = Guid.NewGuid();
        var offer = BookingTestData.CreateOffer(hostId: hostId);

        var result = Request(offer, GuestId.Create(hostId).Value, 2, new[] { PrimaryAttendee() });

        Assert.Equal("Booking.OwnDinner", result.FirstError.Code);
    }

    [Fact]
    public void Request_WhenOfferNotPublished_ReturnsDinnerNotBookable()
    {
        var offer = BookingTestData.CreateOffer(status: "DRAFT");

        var result = Request(offer, GuestId.Create(Guid.NewGuid()).Value, 2, new[] { PrimaryAttendee() });

        Assert.Equal("Booking.DinnerNotBookable", result.FirstError.Code);
    }

    [Fact]
    public void Request_WhenBookingClosed_ReturnsBookingClosed()
    {
        var offer = BookingTestData.CreateOffer(bookingClosesAtUtc: Now);

        var result = Request(offer, GuestId.Create(Guid.NewGuid()).Value, 1, new[] { PrimaryAttendee() });

        Assert.Equal("Booking.BookingClosed", result.FirstError.Code);
    }

    [Fact]
    public void Request_WhenSoldOut_ReturnsSoldOut()
    {
        var offer = BookingTestData.CreateOffer(availableSlots: 1);

        var result = Request(offer, GuestId.Create(Guid.NewGuid()).Value, 2, new[] { PrimaryAttendee() });

        Assert.Equal("Booking.SoldOut", result.FirstError.Code);
    }

    [Fact]
    public void Request_WhenBillPricingVersionStale_ReturnsPriceChanged()
    {
        var offer = BookingTestData.CreateOffer(pricingVersion: 2);
        var staleBill = BookingTestData.CreateBill(BookingTestData.CreateOffer(pricingVersion: 1), 2);

        var result = BookingAggregate.Request(
            BookingId.CreateUnique(),
            offer,
            GuestId.Create(Guid.NewGuid()).Value,
            SlotCount.Create(2).Value,
            new[] { PrimaryAttendee() },
            null,
            staleBill,
            Now);

        Assert.Equal("Booking.PriceChanged", result.FirstError.Code);
    }

    [Fact]
    public void Request_WhenBillCurrencyDiffers_ReturnsPriceChanged()
    {
        var offer = BookingTestData.CreateOffer(currency: "INR");
        var dollarBill = BookingTestData.CreateBill(BookingTestData.CreateOffer(currency: "USD"), 2);

        var result = BookingAggregate.Request(
            BookingId.CreateUnique(),
            offer,
            GuestId.Create(Guid.NewGuid()).Value,
            SlotCount.Create(2).Value,
            new[] { PrimaryAttendee() },
            null,
            dollarBill,
            Now);

        Assert.Equal("Booking.PriceChanged", result.FirstError.Code);
    }

    [Fact]
    public void Request_WhenAttendeesExceedSlots_ReturnsAttendeesExceedSlots()
    {
        var offer = BookingTestData.CreateOffer();

        var result = Request(
            offer,
            GuestId.Create(Guid.NewGuid()).Value,
            1,
            new[] { PrimaryAttendee(), NonPrimaryAttendee() });

        Assert.Equal("Booking.AttendeesExceedSlots", result.FirstError.Code);
    }

    [Fact]
    public void Request_WithoutExactlyOnePrimaryAttendee_ReturnsPrimaryAttendeeRequired()
    {
        var offer = BookingTestData.CreateOffer();
        var guestId = GuestId.Create(Guid.NewGuid()).Value;

        var none = Request(offer, guestId, 2, new[] { NonPrimaryAttendee() });
        var two = Request(offer, guestId, 2, new[] { PrimaryAttendee(), PrimaryAttendee() });

        Assert.Equal("Booking.PrimaryAttendeeRequired", none.FirstError.Code);
        Assert.Equal("Booking.PrimaryAttendeeRequired", two.FirstError.Code);
    }

    [Theory]
    [InlineData("UNKNOWN", "INSTANT")]
    [InlineData("MODERATE", "UNKNOWN")]
    public void Request_WithUnknownSnapshotStrings_ReturnsParsingError(string policyType, string bookingMode)
    {
        var offer = BookingTestData.CreateOffer(
            bookingMode: bookingMode,
            cancellationPolicyType: policyType);

        var result = Request(offer, GuestId.Create(Guid.NewGuid()).Value, 2, new[] { PrimaryAttendee() });

        Assert.True(result.IsError);
        Assert.Equal(
            policyType == "UNKNOWN"
                ? "Booking.UnknownCancellationPolicyType"
                : "Booking.UnknownBookingMode",
            result.FirstError.Code);
    }

    private static ErrorOr<BookingAggregate> Request(
        BlaBlaDinner.Domain.Booking.BookingAggregate.DinnerOffer offer,
        GuestId guestId,
        int slots,
        IEnumerable<Attendee> attendees) =>
        BookingAggregate.Request(
            BookingId.CreateUnique(),
            offer,
            guestId,
            SlotCount.Create(slots).Value,
            attendees,
            null,
            BookingTestData.CreateBill(offer, slots),
            Now);

    private static Attendee PrimaryAttendee() =>
        Attendee.Create(AttendeeId.CreateUnique(), "Guest", null, isPrimary: true).Value;

    private static Attendee NonPrimaryAttendee() =>
        Attendee.Create(AttendeeId.CreateUnique(), "Friend", null, isPrimary: false).Value;
}
