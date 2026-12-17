using BlaBlaDinner.Domain.Booking.BookingAggregate.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Booking;

public class BookingEligibilityPolicyTests
{
    private static readonly DateTime Now = BookingTestData.Now;

    [Fact]
    public void EnsureRequestable_WithPublishedOpenOffer_ReturnsSuccess()
    {
        var offer = BookingTestData.CreateOffer(minSlots: 1, maxSlots: 4, availableSlots: 5);

        var result = BookingEligibilityPolicy.EnsureRequestable(
            offer, GuestId.Create(Guid.NewGuid()).Value, 2, Now);

        Assert.False(result.IsError);
    }

    [Fact]
    public void EnsureRequestable_WhenGuestIsHost_ReturnsOwnDinner()
    {
        var hostId = Guid.NewGuid();
        var offer = BookingTestData.CreateOffer(hostId: hostId);

        var result = BookingEligibilityPolicy.EnsureRequestable(
            offer, GuestId.Create(hostId).Value, 2, Now);

        Assert.True(result.IsError);
        Assert.Equal("Booking.OwnDinner", result.FirstError.Code);
    }

    [Fact]
    public void EnsureRequestable_WhenOfferNotPublished_ReturnsDinnerNotBookable()
    {
        var offer = BookingTestData.CreateOffer(status: "DRAFT");

        var result = BookingEligibilityPolicy.EnsureRequestable(
            offer, GuestId.Create(Guid.NewGuid()).Value, 2, Now);

        Assert.True(result.IsError);
        Assert.Equal("Booking.DinnerNotBookable", result.FirstError.Code);
    }

    [Fact]
    public void EnsureRequestable_AtBookingCloseBoundary_ReturnsBookingClosed()
    {
        var offer = BookingTestData.CreateOffer(bookingClosesAtUtc: Now);
        var guestId = GuestId.Create(Guid.NewGuid()).Value;

        var atBoundary = BookingEligibilityPolicy.EnsureRequestable(offer, guestId, 1, Now);
        var afterBoundary = BookingEligibilityPolicy.EnsureRequestable(offer, guestId, 1, Now.AddTicks(1));

        Assert.Equal("Booking.BookingClosed", atBoundary.FirstError.Code);
        Assert.Equal("Booking.BookingClosed", afterBoundary.FirstError.Code);
    }

    [Fact]
    public void EnsureRequestable_WithSlotsOutsideOffer_ReturnsInvalidSlotCount()
    {
        var offer = BookingTestData.CreateOffer(minSlots: 2, maxSlots: 4);
        var guestId = GuestId.Create(Guid.NewGuid()).Value;

        var tooFew = BookingEligibilityPolicy.EnsureRequestable(offer, guestId, 0, Now);
        var belowMin = BookingEligibilityPolicy.EnsureRequestable(offer, guestId, 1, Now);
        var aboveMax = BookingEligibilityPolicy.EnsureRequestable(offer, guestId, 5, Now);

        Assert.Equal("Booking.Invalid", tooFew.FirstError.Code);
        Assert.Equal("Booking.Invalid", belowMin.FirstError.Code);
        Assert.Equal("Booking.Invalid", aboveMax.FirstError.Code);
    }

    [Fact]
    public void EnsureRequestable_WhenSlotsExceedAvailability_ReturnsSoldOut()
    {
        var offer = BookingTestData.CreateOffer(minSlots: 1, maxSlots: 4, availableSlots: 2);

        var result = BookingEligibilityPolicy.EnsureRequestable(
            offer, GuestId.Create(Guid.NewGuid()).Value, 3, Now);

        Assert.True(result.IsError);
        Assert.Equal("Booking.SoldOut", result.FirstError.Code);
    }
}
