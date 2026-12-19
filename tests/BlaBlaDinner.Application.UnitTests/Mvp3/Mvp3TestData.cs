using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Enums;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Entities;
using BlaBlaDinner.Domain.Booking.BookingAggregate.Services;
using BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using Moq;
using BookingAggregate = BlaBlaDinner.Domain.Booking.BookingAggregate.Booking;
using DinnerAggregate = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner;
using HostIdVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.HostId;
using MenuRefVo = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.MenuRef;
using BookingIdVo = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.BookingId;
using BookingDinnerId = BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.DinnerId;

namespace BlaBlaDinner.Application.UnitTests.Mvp3;

internal static class Mvp3TestData
{
    public static readonly DateTime Now = new(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);

    public static Mock<IUnitOfWork> CreateUnitOfWork()
    {
        var mock = new Mock<IUnitOfWork>();
        mock.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        return mock;
    }

    public static Mock<IDateTimeProvider> CreateDateTimeProvider()
    {
        var mock = new Mock<IDateTimeProvider>();
        mock.SetupGet(x => x.UtcNow).Returns(Now);
        return mock;
    }

    public static DinnerAggregate CreatePublishedDinner(out Guid hostId, int totalSlots = 5)
    {
        hostId = Guid.NewGuid();
        var dinner = DinnerAggregate.Draft(
            HostIdVo.Create(hostId).Value,
            BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.DinnerTitle.Create("Sunday Dinner").Value,
            BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.DinnerDescription.Create("Home cooked").Value,
            MenuRefVo.Create(Guid.NewGuid(), 1).Value,
            Now);

        var start = Now.AddDays(2);
        var schedule = BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.DinnerSchedule.Create(
            start, start.AddHours(3), "Asia/Kolkata", start.AddHours(-1)).Value;
        Assert.False(dinner.SetVenue(CreateVenue(), hostId, Now).IsError);
        Assert.False(dinner.SetSchedule(schedule, hostId, Now).IsError);
        Assert.False(dinner.SetCapacityAndPrice(
            Capacity.Create(totalSlots, 1, Math.Min(4, totalSlots)).Value,
            Money.Create(1500, "INR").Value, hostId, Now).IsError);
        Assert.False(dinner.Publish(CreateSnapshot(dinner.MenuRef), true, hostId, Now).IsError);
        return dinner;
    }

    public static DinnerOffer CreateOffer(Guid hostId, Guid dinnerId, Guid menuId, string bookingMode = "REQUIRES_APPROVAL") =>
        new(
            BookingDinnerId.Create(dinnerId).Value,
            BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.HostId.Create(hostId).Value,
            BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.MenuId.Create(menuId).Value,
            "PUBLISHED",
            Money.Create(1500, "INR").Value,
            1, 1, 4, 5,
            bookingMode, "MODERATE", 24,
            Now.AddDays(2), "Asia/Kolkata", Now.AddDays(2).AddHours(-1));

    public static BookingAggregate CreateBooking(
        DinnerOffer offer, Guid guestId, string status = "REQUESTED", int version = 1)
    {
        var booking = BookingAggregate.Request(
            BookingIdVo.CreateUnique(),
            offer,
            BlaBlaDinner.Domain.Booking.BookingAggregate.ValueObjects.GuestId.Create(guestId).Value,
            SlotCount.Create(2).Value,
            [Attendee.Create(AttendeeId.CreateUnique(), "Guest", null, true).Value],
            null,
            BillFactory.Create(BillId.CreateUnique(), offer, 2, new PricingConfiguration(0.05m, 0.18m), Now).Value,
            Now).Value;

        switch (status)
        {
            case "PENDING":
                Assert.False(booking.AwaitHostApproval(
                    ApprovalDeadline.Create(Now.AddHours(2), Now).Value, Now.AddMinutes(1)).IsError);
                break;
            case "CONFIRMED":
                Assert.False(booking.Confirm(DecisionBy.Host, offer.HostId.Value, Now.AddMinutes(1)).IsError);
                break;
        }

        return booking;
    }

    public static ReviewOpportunity CreateOpportunity(
        BookingIdVo bookingId, Guid dinnerId, Guid hostId, Guid guestId, Guid menuId, bool attended = true)
    {
        var result = ReviewOpportunity.Open(
            BlaBlaDinner.Domain.Reviews.Shared.BookingId.Rehydrate(bookingId.Value),
            BlaBlaDinner.Domain.Reviews.Shared.DinnerId.Rehydrate(dinnerId),
            BlaBlaDinner.Domain.Reviews.Shared.HostId.Rehydrate(hostId),
            BlaBlaDinner.Domain.Reviews.Shared.GuestId.Rehydrate(guestId),
            BlaBlaDinner.Domain.Reviews.Shared.MenuId.Rehydrate(menuId),
            attended, Now, Now);
        Assert.False(result.IsError);
        return result.Value;
    }

    public static Review SubmitReview(
        BookingIdVo bookingId,
        Guid dinnerId,
        ReviewerRef author,
        SubjectRef subject,
        Guid subjectOwnerId,
        int overall = 5)
    {
        var result = Review.Submit(
            ReviewId.CreateUnique(),
            BlaBlaDinner.Domain.Reviews.Shared.BookingId.Rehydrate(bookingId.Value),
            BlaBlaDinner.Domain.Reviews.Shared.DinnerId.Rehydrate(dinnerId),
            author,
            subject,
            subjectOwnerId,
            RatingScore.Create(overall).Value,
            [],
            ReviewText.Create("Title", "A lovely evening").Value,
            Now);
        Assert.False(result.IsError);
        return result.Value;
    }

    public static RatingSummary CreateSummary(SubjectRef subject)
    {
        var result = RatingSummary.Create(subject, Now);
        Assert.False(result.IsError);
        return result.Value;
    }

    private static BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.Venue CreateVenue()
    {
        var address = Address.Create("1 Main St", null, "Indiranagar", "Bengaluru", "KA", "560038", "IN").Value;
        var point = GeoPoint.Create(12.97163, 77.59468).Value;
        return BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.Venue.Create(
            address, point, PublicArea.Create("Indiranagar", point, 500).Value, "Ring bell");
    }

    private static BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.MenuSnapshot CreateSnapshot(
        MenuRefVo menuRef) =>
        BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects.MenuSnapshot.Create(
            "Tasting Menu", "Italian", menuRef.MenuId, menuRef.MenuVersion, Now, []).Value;
}
