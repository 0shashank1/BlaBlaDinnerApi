using BlaBlaDinner.Domain.Booking.BookingAggregate.Entities;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Events;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BookingAggregate = BlaBlaDinner.Domain.Booking.BookingAggregate.Booking;

namespace BlaBlaDinner.Domain.UnitTests.Booking;

public class BookingReduceSlotsTests
{
    private static readonly DateTime Now = BookingTestData.Now;

    [Fact]
    public void ReduceSlots_WhenFewerSlots_RecalculatesBillAndRaisesEvent()
    {
        var booking = CreateConfirmed(out var offer, out _);
        var oldBillId = booking.Bill.Id;
        var oldVersion = booking.Version;

        var result = booking.ReduceSlots(SlotCount.Create(1).Value, offer, BookingTestData.Config, Now.AddMinutes(2));

        Assert.False(result.IsError);
        Assert.Equal(1, booking.Slots.Value);
        Assert.NotEqual(oldBillId, booking.Bill.Id);
        Assert.Equal(1845, booking.Bill.Total.Amount);
        Assert.Equal(oldVersion + 1, booking.Version);
        var evt = Assert.IsType<BookingSlotsReduced>(booking.DomainEvents.Last());
        Assert.Equal(1, evt.Slots);
        Assert.Equal(1845, evt.TotalMinorUnits);
        Assert.Equal("INR", evt.Currency);
    }

    [Fact]
    public void ReduceSlots_WithSameOrMoreSlots_ReturnsInvalid()
    {
        var booking = CreateConfirmed(out var offer, out _);

        var same = booking.ReduceSlots(SlotCount.Create(2).Value, offer, BookingTestData.Config, Now.AddMinutes(1));
        var more = booking.ReduceSlots(SlotCount.Create(3).Value, offer, BookingTestData.Config, Now.AddMinutes(1));

        Assert.Equal("Booking.Invalid", same.FirstError.Code);
        Assert.Contains("fewer", same.FirstError.Description, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Booking.Invalid", more.FirstError.Code);
    }

    [Fact]
    public void ReduceSlots_WithDifferentDinner_ReturnsInvalid()
    {
        var booking = CreateConfirmed(out _, out _);
        var wrongOffer = BookingTestData.CreateOffer(dinnerId: Guid.NewGuid());

        var result = booking.ReduceSlots(SlotCount.Create(1).Value, wrongOffer, BookingTestData.Config, Now.AddMinutes(1));

        Assert.Equal("Booking.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void ReduceSlots_BelowOfferMinimum_ReturnsInvalid()
    {
        var booking = CreateConfirmed(out var offer, out _);
        var stricterOffer = BookingTestData.CreateOffer(dinnerId: offer.DinnerId.Value, minSlots: 2);

        var result = booking.ReduceSlots(SlotCount.Create(1).Value, stricterOffer, BookingTestData.Config, Now.AddMinutes(1));

        Assert.Equal("Booking.Invalid", result.FirstError.Code);
        Assert.Equal(2, booking.Slots.Value);
    }

    [Fact]
    public void ReduceSlots_WhenAttendeesExceedNewSlots_ReturnsAttendeesExceedSlots()
    {
        var offer = BookingTestData.CreateOffer();
        var guestId = Guid.NewGuid();
        var booking = BookingTestData.CreateRequestedBooking(
            offer,
            guestId,
            slots: 3,
            attendees: new[]
            {
                Attendee.Create(AttendeeId.CreateUnique(), "Guest", null, isPrimary: true).Value,
                Attendee.Create(AttendeeId.CreateUnique(), "Friend", null, isPrimary: false).Value
            });
        Assert.False(booking.Confirm(DecisionBy.System, guestId, Now.AddMinutes(1)).IsError);

        var result = booking.ReduceSlots(SlotCount.Create(1).Value, offer, BookingTestData.Config, Now.AddMinutes(2));

        Assert.Equal("Booking.AttendeesExceedSlots", result.FirstError.Code);
        Assert.Equal(3, booking.Slots.Value);
    }

    [Fact]
    public void ReduceSlots_WhenTerminal_ReturnsTerminal()
    {
        var booking = CreateConfirmed(out var offer, out _);
        Assert.False(booking.Complete(Now.AddMinutes(2)).IsError);

        var result = booking.ReduceSlots(SlotCount.Create(1).Value, offer, BookingTestData.Config, Now.AddMinutes(3));

        Assert.Equal("Booking.Terminal", result.FirstError.Code);
    }

    private static BookingAggregate CreateConfirmed(
        out BlaBlaDinner.Domain.Booking.BookingAggregate.DinnerOffer offer,
        out Guid guestId)
    {
        var booking = BookingTestData.CreateRequestedBooking(out offer, out guestId);
        Assert.False(booking.Confirm(DecisionBy.System, guestId, Now.AddMinutes(1)).IsError);
        return booking;
    }
}
