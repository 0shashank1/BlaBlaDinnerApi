using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Events;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using DinnerAggregate = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner;

namespace BlaBlaDinner.Domain.UnitTests.Dinner;

public class DinnerStateAndReservationTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void SetPolicies_StoresNormalizedRulesTagsAndRaisesEvent()
    {
        var dinner = CreateDraft(out var hostId);

        var result = dinner.SetPolicies(
            BookingPolicy.Create(BookingMode.RequiresApproval, 6).Value,
            CancellationPolicy.Create(CancellationPolicyType.Strict, 12).Value,
            new[] { "  BYO  ", " ", "No shoes" },
            new[] { DietaryTag.Vegetarian },
            new[] { CuisineTag.Create("italian").Value },
            hostId,
            Now);

        Assert.False(result.IsError);
        Assert.Equal(new[] { "BYO", "No shoes" }, dinner.HouseRules.ToArray());
        Assert.Equal(DietaryTag.Vegetarian, Assert.Single(dinner.DietaryTags));
        Assert.Equal("ITALIAN", Assert.Single(dinner.CuisineTags).Value);
        var evt = Assert.IsType<DinnerPoliciesSet>(dinner.DomainEvents.Last());
        Assert.Equal("REQUIRES_APPROVAL", evt.BookingMode);
        Assert.Equal("STRICT", evt.CancellationType);
    }

    [Fact]
    public void SetVenueAndSchedule_WhenReserved_AreFrozen()
    {
        var dinner = CreatePublishedDinner(out var hostId);
        dinner.ReserveSeats(BookingId.Create(Guid.NewGuid()).Value, GuestId.Create(Guid.NewGuid()).Value, 2, 1, Now);
        var scheduleStart = dinner.Schedule!.StartAtUtc;

        var venue = dinner.SetVenue(CreateVenue(13.0, 77.0), hostId, Now.AddMinutes(1));
        var schedule = dinner.SetSchedule(
            DinnerSchedule.Create(Now.AddDays(3), Now.AddDays(3).AddHours(3), "Asia/Kolkata", Now.AddDays(3).AddHours(-1)).Value,
            hostId,
            Now.AddMinutes(1));

        Assert.True(venue.IsError);
        Assert.Equal("Dinner.Invalid", venue.FirstError.Code);
        Assert.Contains("DINNER_SCHEDULE_FROZEN", venue.FirstError.Description);
        Assert.True(schedule.IsError);
        Assert.Contains("DINNER_SCHEDULE_FROZEN", schedule.FirstError.Description);
        Assert.Equal(scheduleStart, dinner.Schedule.StartAtUtc);
    }

    [Fact]
    public void SetCapacityAndPrice_WhenCapacityBelowReserved_ReturnsError()
    {
        var dinner = CreatePublishedDinner(out var hostId);
        dinner.ReserveSeats(BookingId.Create(Guid.NewGuid()).Value, GuestId.Create(Guid.NewGuid()).Value, 3, 1, Now);
        var tooSmall = Capacity.Create(2, 1, 2).Value;

        var setResult = dinner.SetCapacityAndPrice(tooSmall, Money.Create(1500, "INR").Value, hostId, Now.AddMinutes(1));
        var changeResult = dinner.ChangeDetails(null, null, tooSmall, null, null, null, null, hostId, Now.AddMinutes(1));

        Assert.True(setResult.IsError);
        Assert.Contains("CAPACITY_BELOW_RESERVED", setResult.FirstError.Description);
        Assert.True(changeResult.IsError);
        Assert.Contains("CAPACITY_BELOW_RESERVED", changeResult.FirstError.Description);
        Assert.Equal(5, dinner.Capacity!.TotalSlots);
    }

    [Fact]
    public void CloseBookingAndReopenBooking_TransitionBetweenPublishedAndBookingClosed()
    {
        var dinner = CreatePublishedDinner(out var hostId);

        var close = dinner.CloseBooking(hostId, Now.AddMinutes(1));

        Assert.False(close.IsError);
        Assert.Equal(DinnerStatus.BookingClosed, dinner.Status);
        Assert.Contains(dinner.DomainEvents, e => e is DinnerBookingClosed);

        var rejected = dinner.ReserveSeats(
            BookingId.Create(Guid.NewGuid()).Value,
            GuestId.Create(Guid.NewGuid()).Value,
            1,
            1,
            Now.AddMinutes(2));
        Assert.Equal(ReservationRejectionReason.BookingClosed, rejected);

        var reopen = dinner.ReopenBooking(hostId, Now.AddMinutes(3));

        Assert.False(reopen.IsError);
        Assert.Equal(DinnerStatus.Published, dinner.Status);
        Assert.Contains(dinner.DomainEvents, e => e is DinnerBookingReopened);
    }

    [Fact]
    public void CloseBooking_WhenDraft_ReturnsNotPublished()
    {
        var dinner = CreateDraft(out var hostId);

        var result = dinner.CloseBooking(hostId, Now);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.NotPublished", result.FirstError.Code);
    }

    [Fact]
    public void ReopenBooking_WhenPublished_ReturnsNotClosed()
    {
        var dinner = CreatePublishedDinner(out var hostId);

        var result = dinner.ReopenBooking(hostId, Now.AddMinutes(1));

        Assert.True(result.IsError);
        Assert.Equal("Dinner.NotClosed", result.FirstError.Code);
    }

    [Fact]
    public void Publish_WhenAlreadyPublished_ReturnsNotDraft()
    {
        var dinner = CreatePublishedDinner(out var hostId);

        var result = dinner.Publish(CreateSnapshot(dinner.MenuRef), true, hostId, Now.AddMinutes(1));

        Assert.True(result.IsError);
        Assert.Equal("Dinner.NotDraft", result.FirstError.Code);
    }

    [Fact]
    public void Cancel_ByOwner_TerminatesDinnerAndBlocksFurtherEdits()
    {
        var dinner = CreatePublishedDinner(out var hostId);

        var cancel = dinner.Cancel("Host unavailable", hostId, Now.AddMinutes(1));
        var edit = dinner.ChangeDetails(null, null, null, Money.Create(1600, "INR").Value, null, null, null, hostId, Now.AddMinutes(2));

        Assert.False(cancel.IsError);
        Assert.Equal(DinnerStatus.Cancelled, dinner.Status);
        var evt = Assert.IsType<DinnerCancelled>(dinner.DomainEvents.Last());
        Assert.Equal("Host unavailable", evt.Reason);
        Assert.True(edit.IsError);
        Assert.Equal("Dinner.Terminal", edit.FirstError.Code);
    }

    [Fact]
    public void Complete_WhenPublished_TerminatesDinnerAndRejectsReservations()
    {
        var dinner = CreatePublishedDinner(out var hostId);

        var complete = dinner.Complete(Now.AddDays(3), hostId);
        var reason = dinner.ReserveSeats(
            BookingId.Create(Guid.NewGuid()).Value,
            GuestId.Create(Guid.NewGuid()).Value,
            1,
            1,
            Now.AddMinutes(1));

        Assert.False(complete.IsError);
        Assert.Equal(DinnerStatus.Completed, dinner.Status);
        Assert.Contains(dinner.DomainEvents, e => e is DinnerCompleted);
        Assert.Equal(ReservationRejectionReason.DinnerNotAvailable, reason);
    }

    [Fact]
    public void OwnerOnlyCommands_WhenActorIsNotHost_ReturnNotOwner()
    {
        var dinner = CreatePublishedDinner(out _);
        var otherHost = Guid.NewGuid();

        var close = dinner.CloseBooking(otherHost, Now.AddMinutes(1));
        var cancel = dinner.Cancel("Not yours", otherHost, Now.AddMinutes(1));
        var complete = dinner.Complete(Now.AddMinutes(1), otherHost);

        Assert.Equal("Dinner.NotOwner", close.FirstError.Code);
        Assert.Equal("Dinner.NotOwner", cancel.FirstError.Code);
        Assert.Equal("Dinner.NotOwner", complete.FirstError.Code);
    }

    [Fact]
    public void ReserveSeats_WhenBookingWindowClosed_RejectsBookingClosed()
    {
        var dinner = CreatePublishedDinner(out _, bookingClosesAtUtc: Now.AddHours(1));

        var reason = dinner.ReserveSeats(
            BookingId.Create(Guid.NewGuid()).Value,
            GuestId.Create(Guid.NewGuid()).Value,
            1,
            1,
            Now.AddHours(2));

        Assert.Equal(ReservationRejectionReason.BookingClosed, reason);
        Assert.Empty(dinner.Allocations);
    }

    [Fact]
    public void ReserveSeats_ForHostOrInvalidSlotCount_RejectsNotAvailable()
    {
        var dinner = CreatePublishedDinner(out var hostId);
        var guestId = GuestId.Create(Guid.NewGuid()).Value;

        var ownDinner = dinner.ReserveSeats(BookingId.Create(Guid.NewGuid()).Value, GuestId.Create(hostId).Value, 1, 1, Now);
        var tooFew = dinner.ReserveSeats(BookingId.Create(Guid.NewGuid()).Value, guestId, 0, 1, Now);
        var tooMany = dinner.ReserveSeats(BookingId.Create(Guid.NewGuid()).Value, guestId, 5, 1, Now);

        Assert.Equal(ReservationRejectionReason.DinnerNotAvailable, ownDinner);
        Assert.Equal(ReservationRejectionReason.DinnerNotAvailable, tooFew);
        Assert.Equal(ReservationRejectionReason.DinnerNotAvailable, tooMany);
        Assert.Empty(dinner.Allocations);
    }

    [Fact]
    public void ReserveSeats_SameGuestWithDifferentBooking_RejectsNotAvailable()
    {
        var dinner = CreatePublishedDinner(out _);
        var guestId = GuestId.Create(Guid.NewGuid()).Value;

        var first = dinner.ReserveSeats(BookingId.Create(Guid.NewGuid()).Value, guestId, 1, 1, Now);
        var second = dinner.ReserveSeats(BookingId.Create(Guid.NewGuid()).Value, guestId, 1, 1, Now.AddMinutes(1));

        Assert.Null(first);
        Assert.Equal(ReservationRejectionReason.DinnerNotAvailable, second);
        Assert.Single(dinner.Allocations);
    }

    [Fact]
    public void ReleaseSeats_WithUnknownBooking_IsNoOp()
    {
        var dinner = CreatePublishedDinner(out _);
        var eventCount = dinner.DomainEvents.Count;

        dinner.ReleaseSeats(BookingId.Create(Guid.NewGuid()).Value, Now.AddMinutes(1));

        Assert.Equal(eventCount, dinner.DomainEvents.Count);
        Assert.Empty(dinner.Allocations);
    }

    [Fact]
    public void DinnerPublished_ContainsOnlyPublicVenueProjection()
    {
        var dinner = CreatePublishedDinner(out _, totalSlots: 5);

        var evt = Assert.IsType<DinnerPublished>(dinner.DomainEvents.OfType<DinnerPublished>().Single());

        Assert.Equal("Indiranagar", evt.Locality);
        Assert.Equal(dinner.Venue!.PublicArea.ApproximatePoint.Latitude, evt.ApproximateLatitude);
        Assert.Equal(dinner.Venue.PublicArea.ApproximatePoint.Longitude, evt.ApproximateLongitude);
        Assert.Equal(dinner.Venue.PublicArea.RadiusMeters, evt.RadiusMeters);
        Assert.Equal(5, evt.TotalSlots);
        Assert.Equal(5, evt.AvailableSlots);
    }

    private static DinnerAggregate CreateDraft(out Guid hostId)
    {
        hostId = Guid.NewGuid();
        return DinnerAggregate.Draft(
            HostId.Create(hostId).Value,
            DinnerTitle.Create("Pasta Night").Value,
            DinnerDescription.Create("Homemade").Value,
            MenuRef.Create(Guid.NewGuid(), 1).Value,
            Now);
    }

    private static DinnerAggregate CreatePublishedDinner(
        out Guid hostId,
        int totalSlots = 5,
        DateTime? bookingClosesAtUtc = null)
    {
        var dinner = CreateDraft(out hostId);
        var start = Now.AddDays(2);
        var schedule = DinnerSchedule.Create(
            start,
            start.AddHours(3),
            "Asia/Kolkata",
            bookingClosesAtUtc ?? start.AddHours(-1)).Value;

        Assert.False(dinner.SetVenue(CreateVenue(12.97163, 77.59468), hostId, Now).IsError);
        Assert.False(dinner.SetSchedule(schedule, hostId, Now).IsError);
        Assert.False(dinner.SetCapacityAndPrice(
            Capacity.Create(totalSlots, 1, Math.Min(4, totalSlots)).Value,
            Money.Create(1500, "INR").Value,
            hostId,
            Now).IsError);
        Assert.False(dinner.Publish(CreateSnapshot(dinner.MenuRef), true, hostId, Now).IsError);
        return dinner;
    }

    private static Venue CreateVenue(double latitude, double longitude)
    {
        var address = Address.Create("1 Main St", null, "Indiranagar", "Bengaluru", "KA", "560038", "IN").Value;
        var point = GeoPoint.Create(latitude, longitude).Value;
        return Venue.Create(address, point, PublicArea.Create("Indiranagar", point, 500).Value, "Ring bell");
    }

    private static MenuSnapshot CreateSnapshot(MenuRef menuRef) =>
        MenuSnapshot.Create(
            "Tasting Menu",
            "Italian",
            menuRef.MenuId,
            menuRef.MenuVersion,
            Now,
            Array.Empty<MenuSectionSnapshot>()).Value;
}
