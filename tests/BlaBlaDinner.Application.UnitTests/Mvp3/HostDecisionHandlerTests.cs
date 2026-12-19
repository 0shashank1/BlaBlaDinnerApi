using BlaBlaDinner.Application.Bookings.Commands.ApproveBooking;
using BlaBlaDinner.Application.Bookings.Commands.RecordNoShow;
using BlaBlaDinner.Application.Bookings.Commands.RejectBooking;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Dinners.Commands.CompleteDinner;
using BlaBlaDinner.Application.Dinners.Queries.ListDinnerBookings;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using Moq;
using BookingAggregate = BlaBlaDinner.Domain.Booking.BookingAggregate.Booking;
using DinnerAggregate = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner;
using BookingDinnerId = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.DinnerId;

namespace BlaBlaDinner.Application.UnitTests.Mvp3;

public class HostDecisionHandlerTests
{
    [Fact]
    public async Task Approve_ByDinnerHost_ConfirmsAndPersistsExpectedVersion()
    {
        var dinner = Mvp3TestData.CreatePublishedDinner(out var hostId);
        var offer = Mvp3TestData.CreateOffer(hostId, dinner.Id.Value, dinner.MenuRef.MenuId);
        var booking = Mvp3TestData.CreateBooking(offer, Guid.NewGuid(), "PENDING");
        var bookings = new Mock<IBookingRepository>();
        bookings.Setup(x => x.FindByIdAsync(booking.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booking);
        var unitOfWork = Mvp3TestData.CreateUnitOfWork();

        var result = await new ApproveBookingCommandHandler(
            bookings.Object, unitOfWork.Object, Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new ApproveBookingCommand(hostId, booking.Id.Value, "Looks good"), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(BookingStatus.Confirmed, result.Value.Status);
        Assert.Equal("Looks good", result.Value.Decision!.Reason);
        bookings.Verify(x => x.SaveAsync(booking, 2, It.IsAny<CancellationToken>()), Times.Once);
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Approve_ByNonHost_ReturnsNotHostAndDoesNotSave()
    {
        var dinner = Mvp3TestData.CreatePublishedDinner(out var hostId);
        var offer = Mvp3TestData.CreateOffer(hostId, dinner.Id.Value, dinner.MenuRef.MenuId);
        var booking = Mvp3TestData.CreateBooking(offer, Guid.NewGuid(), "PENDING");
        var bookings = new Mock<IBookingRepository>();
        bookings.Setup(x => x.FindByIdAsync(booking.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(booking);

        var result = await new ApproveBookingCommandHandler(
            bookings.Object, Mvp3TestData.CreateUnitOfWork().Object,
            Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new ApproveBookingCommand(Guid.NewGuid(), booking.Id.Value, null), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Booking.NotHost", result.FirstError.Code);
        bookings.Verify(x => x.SaveAsync(It.IsAny<BookingAggregate>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Reject_ByHost_ReleasesReservedSeats()
    {
        var dinner = Mvp3TestData.CreatePublishedDinner(out var hostId);
        var offer = Mvp3TestData.CreateOffer(hostId, dinner.Id.Value, dinner.MenuRef.MenuId);
        var booking = Mvp3TestData.CreateBooking(offer, Guid.NewGuid(), "PENDING");
        dinner.ReserveSeats(
            BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.BookingId.Rehydrate(booking.Id.Value),
            BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.GuestId.Rehydrate(booking.GuestId.Value),
            2, 1, Mvp3TestData.Now);

        var bookings = new Mock<IBookingRepository>();
        bookings.Setup(x => x.FindByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);
        var dinners = new Mock<IDinnerRepository>();
        dinners.Setup(x => x.FindByIdAsync(dinner.Id, It.IsAny<CancellationToken>())).ReturnsAsync(dinner);
        var unitOfWork = Mvp3TestData.CreateUnitOfWork();

        var result = await new RejectBookingCommandHandler(
            bookings.Object, dinners.Object, unitOfWork.Object, Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new RejectBookingCommand(hostId, booking.Id.Value, "Not a fit"), CancellationToken.None);

        Assert.False(result.IsError);
        Assert.Equal(BookingStatus.Rejected, result.Value.Status);
        Assert.Equal(5, dinner.AvailableSlots);
        Assert.DoesNotContain(dinner.Allocations, allocation => allocation.IsReserved);
        dinners.Verify(x => x.SaveAsync(dinner, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NoShow_WhenBookingNotConfirmed_ReturnsNotConfirmed()
    {
        var dinner = Mvp3TestData.CreatePublishedDinner(out var hostId);
        var offer = Mvp3TestData.CreateOffer(hostId, dinner.Id.Value, dinner.MenuRef.MenuId);
        var booking = Mvp3TestData.CreateBooking(offer, Guid.NewGuid());
        var bookings = new Mock<IBookingRepository>();
        bookings.Setup(x => x.FindByIdAsync(booking.Id, It.IsAny<CancellationToken>())).ReturnsAsync(booking);

        var result = await new RecordNoShowCommandHandler(
            bookings.Object, Mvp3TestData.CreateUnitOfWork().Object,
            Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new RecordNoShowCommand(hostId, booking.Id.Value), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Booking.NotConfirmed", result.FirstError.Code);
    }

    [Fact]
    public async Task CompleteDinner_CompletesConfirmedBookingsAndOpensReviewOpportunities()
    {
        var dinner = Mvp3TestData.CreatePublishedDinner(out var hostId);
        var menuId = dinner.MenuRef.MenuId;
        var offer = Mvp3TestData.CreateOffer(hostId, dinner.Id.Value, menuId);
        var guestId = Guid.NewGuid();
        var confirmed = Mvp3TestData.CreateBooking(offer, guestId, "CONFIRMED");
        var pending = Mvp3TestData.CreateBooking(offer, Guid.NewGuid(), "PENDING");

        var dinners = new Mock<IDinnerRepository>();
        dinners.Setup(x => x.FindByIdAsync(dinner.Id, It.IsAny<CancellationToken>())).ReturnsAsync(dinner);
        var bookings = new Mock<IBookingRepository>();
        bookings.Setup(x => x.FindActiveByDinnerAsync(It.IsAny<BookingDinnerId>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([confirmed, pending]);
        var opportunities = new Mock<IReviewOpportunityRepository>();
        ReviewOpportunity? opened = null;
        opportunities.Setup(x => x.AddAsync(It.IsAny<ReviewOpportunity>(), It.IsAny<CancellationToken>()))
            .Callback<ReviewOpportunity, CancellationToken>((opportunity, _) => opened = opportunity)
            .Returns(Task.CompletedTask);
        var unitOfWork = Mvp3TestData.CreateUnitOfWork();

        var result = await new CompleteDinnerCommandHandler(
            dinners.Object, bookings.Object, opportunities.Object, unitOfWork.Object,
            Mvp3TestData.CreateDateTimeProvider().Object)
            .Handle(new CompleteDinnerCommand(hostId, dinner.Id.Value), CancellationToken.None);

        Assert.False(result.IsError, string.Join("; ", result.Errors.Select(e => e.Code)));
        Assert.Equal("COMPLETED", result.Value.Status.Name);
        Assert.Equal(BookingStatus.Completed, confirmed.Status);
        Assert.Equal(BookingStatus.Rejected, pending.Status);
        Assert.NotNull(opened);
        Assert.Equal(4, opened!.Slots.Count); // guest -> DINNER/HOST/MENU, host -> GUEST
        Assert.Equal(confirmed.Id.Value, opened.BookingId.Value);
        opportunities.Verify(x => x.AddAsync(It.IsAny<ReviewOpportunity>(), It.IsAny<CancellationToken>()), Times.Once);
        bookings.Verify(x => x.SaveAsync(It.IsAny<BookingAggregate>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
        unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ListDinnerBookings_ByNonHost_ReturnsNotOwner()
    {
        var dinner = Mvp3TestData.CreatePublishedDinner(out _);
        var dinners = new Mock<IDinnerRepository>();
        dinners.Setup(x => x.FindByIdAsync(dinner.Id, It.IsAny<CancellationToken>())).ReturnsAsync(dinner);
        var bookings = new Mock<IBookingRepository>();

        var result = await new ListDinnerBookingsQueryHandler(dinners.Object, bookings.Object)
            .Handle(new ListDinnerBookingsQuery(Guid.NewGuid(), dinner.Id.Value), CancellationToken.None);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.NotOwner", result.FirstError.Code);
        bookings.Verify(x => x.ListByDinnerAsync(It.IsAny<BookingDinnerId>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
