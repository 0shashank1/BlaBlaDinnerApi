using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Events;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.Dinner.Events;

namespace BlaBlaDinner.Domain.UnitTests.Dinner;

public class DinnerAggregateTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Draft_CreatesDraftWithMenuRefAndEvent()
    {
        var hostId = HostId.Create(Guid.NewGuid()).Value;
        var menuRef = MenuRef.Create(Guid.NewGuid(), 1).Value;

        var dinner = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner.Draft(
            hostId,
            DinnerTitle.Create("Pasta Night").Value,
            DinnerDescription.Create("Homemade").Value,
            menuRef,
            Now);

        Assert.Equal(DinnerStatus.Draft, dinner.Status);
        Assert.Equal(hostId, dinner.HostId);
        Assert.Equal(menuRef, dinner.MenuRef);
        Assert.Equal(1, dinner.Version);
        Assert.Null(dinner.MenuSnapshot);
        var evt = Assert.IsType<DinnerDrafted>(Assert.Single(dinner.DomainEvents));
        Assert.Equal(dinner.Id.Value, evt.AggregateId);
        Assert.Equal(menuRef.MenuId, evt.MenuId);
    }

    [Fact]
    public void Publish_WithValidState_SetsSnapshotAndPublishes()
    {
        var hostId = HostId.Create(Guid.NewGuid()).Value;
        var dinner = CreatePublishableDraft(hostId);
        var snapshot = CreateSnapshot(dinner.MenuRef);

        var result = dinner.Publish(snapshot, menuIsActive: true, hostId.Value, Now);

        Assert.False(result.IsError);
        Assert.Equal(DinnerStatus.Published, dinner.Status);
        Assert.Same(snapshot, dinner.MenuSnapshot);
        Assert.NotNull(dinner.PublishedAtUtc);
        Assert.Equal(5, dinner.Version); // draft + venue + schedule + capacity/price + publish
        Assert.Contains(dinner.DomainEvents, e => e is DinnerPublished);
    }

    [Fact]
    public void Publish_WhenMenuNotActive_ReturnsError()
    {
        var hostId = HostId.Create(Guid.NewGuid()).Value;
        var dinner = CreatePublishableDraft(hostId);
        var snapshot = CreateSnapshot(dinner.MenuRef);

        var result = dinner.Publish(snapshot, menuIsActive: false, hostId.Value, Now);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.PublicationIncomplete", result.FirstError.Code);
        Assert.Equal(DinnerStatus.Draft, dinner.Status);
    }

    [Fact]
    public void ReserveSeats_WhenPublished_ReservesAndRaisesEvent()
    {
        var hostId = HostId.Create(Guid.NewGuid()).Value;
        var dinner = CreatePublishedDinner(hostId);
        var bookingId = BookingId.Create(Guid.NewGuid()).Value;
        var guestId = GuestId.Create(Guid.NewGuid()).Value;

        var reason = dinner.ReserveSeats(bookingId, guestId, slots: 2, expectedPricingVersion: 1, Now);

        Assert.Null(reason);
        Assert.Equal(2, dinner.ReservedSlots);
        Assert.Equal(3, dinner.AvailableSlots);
        Assert.Single(dinner.Allocations);
        Assert.Contains(dinner.DomainEvents, e => e is SeatsReserved);
    }

    [Fact]
    public void ReserveSeats_WhenPricingVersionStale_Rejects()
    {
        var hostId = HostId.Create(Guid.NewGuid()).Value;
        var dinner = CreatePublishedDinner(hostId);

        var reason = dinner.ReserveSeats(
            BookingId.Create(Guid.NewGuid()).Value,
            GuestId.Create(Guid.NewGuid()).Value,
            slots: 1,
            expectedPricingVersion: 99,
            Now);

        Assert.Equal(ReservationRejectionReason.PriceChanged, reason);
        Assert.Empty(dinner.Allocations);
        Assert.Contains(dinner.DomainEvents, e => e is SeatsReservationRejected);
    }

    [Fact]
    public void ReserveSeats_DuplicateBookingId_IsIdempotent()
    {
        var hostId = HostId.Create(Guid.NewGuid()).Value;
        var dinner = CreatePublishedDinner(hostId);
        var bookingId = BookingId.Create(Guid.NewGuid()).Value;
        var guestId = GuestId.Create(Guid.NewGuid()).Value;

        var first = dinner.ReserveSeats(bookingId, guestId, 2, 1, Now);
        var second = dinner.ReserveSeats(bookingId, guestId, 2, 1, Now);

        Assert.Null(first);
        Assert.Null(second);
        Assert.Single(dinner.Allocations);
        Assert.Equal(2, dinner.ReservedSlots);
    }

    [Fact]
    public void ReserveSeats_WhenSoldOut_Rejects()
    {
        var hostId = HostId.Create(Guid.NewGuid()).Value;
        var dinner = CreatePublishedDinner(hostId, totalSlots: 2);
        dinner.ReserveSeats(BookingId.Create(Guid.NewGuid()).Value, GuestId.Create(Guid.NewGuid()).Value, 2, 1, Now);

        var reason = dinner.ReserveSeats(
            BookingId.Create(Guid.NewGuid()).Value,
            GuestId.Create(Guid.NewGuid()).Value,
            slots: 1,
            expectedPricingVersion: 1,
            Now);

        Assert.Equal(ReservationRejectionReason.SoldOut, reason);
    }

    [Fact]
    public void ReleaseSeats_ReopensAvailability()
    {
        var hostId = HostId.Create(Guid.NewGuid()).Value;
        var dinner = CreatePublishedDinner(hostId, totalSlots: 2);
        var bookingId = BookingId.Create(Guid.NewGuid()).Value;
        dinner.ReserveSeats(bookingId, GuestId.Create(Guid.NewGuid()).Value, 2, 1, Now);
        Assert.True(dinner.IsSoldOut);

        dinner.ReleaseSeats(bookingId, Now.AddMinutes(1));

        Assert.False(dinner.IsSoldOut);
        Assert.Equal(2, dinner.AvailableSlots);
        Assert.Equal(0, dinner.ReservedSlots);
        Assert.Contains(dinner.DomainEvents, e => e is SeatsReleased);
    }

    [Fact]
    public void ChangeDetails_PriceChange_BumpsPricingVersion()
    {
        var hostId = HostId.Create(Guid.NewGuid()).Value;
        var dinner = CreatePublishedDinner(hostId);

        var result = dinner.ChangeDetails(
            title: null,
            description: null,
            capacity: null,
            newPrice: Money.Create(2000, "INR").Value,
            houseRules: null,
            dietaryTags: null,
            cuisineTags: null,
            actorId: hostId.Value,
            utcNow: Now);

        Assert.False(result.IsError);
        Assert.Equal(2, dinner.Pricing!.PricingVersion);
    }

    private static BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner CreatePublishableDraft(HostId hostId)
    {
        var menuRef = MenuRef.Create(Guid.NewGuid(), 1).Value;
        var dinner = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner.Draft(
            hostId,
            DinnerTitle.Create("Pasta Night").Value,
            DinnerDescription.Create("Homemade").Value,
            menuRef,
            Now);

        var address = Address.Create("1 Main St", null, "Indiranagar", "Bengaluru", "KA", "560038", "IN").Value;
        var location = GeoPoint.Create(12.9716, 77.5946).Value;
        var publicArea = PublicArea.Create("Indiranagar", location, 500).Value;
        var venue = Venue.Create(address, location, publicArea, "Ring bell");
        dinner.SetVenue(venue, hostId.Value, Now);

        var schedule = DinnerSchedule.Create(Now.AddDays(2), Now.AddDays(2).AddHours(3), "Asia/Kolkata", Now.AddDays(2).AddHours(-1)).Value;
        dinner.SetSchedule(schedule, hostId.Value, Now);

        var capacity = Capacity.Create(5, 1, 4).Value;
        var price = Money.Create(1500, "INR").Value;
        dinner.SetCapacityAndPrice(capacity, price, hostId.Value, Now);

        return dinner;
    }

    private static BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner CreatePublishedDinner(HostId hostId, int totalSlots = 5)
    {
        var menuRef = MenuRef.Create(Guid.NewGuid(), 1).Value;
        var dinner = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner.Draft(
            hostId,
            DinnerTitle.Create("Pasta Night").Value,
            DinnerDescription.Create("Homemade").Value,
            menuRef,
            Now);

        var address = Address.Create("1 Main St", null, "Indiranagar", "Bengaluru", "KA", "560038", "IN").Value;
        var location = GeoPoint.Create(12.9716, 77.5946).Value;
        var venue = Venue.Create(address, location, PublicArea.Create("Indiranagar", location, 500).Value, null);
        dinner.SetVenue(venue, hostId.Value, Now);
        dinner.SetSchedule(DinnerSchedule.Create(Now.AddDays(2), Now.AddDays(2).AddHours(3), "Asia/Kolkata", Now.AddDays(2).AddHours(-1)).Value, hostId.Value, Now);
        dinner.SetCapacityAndPrice(Capacity.Create(totalSlots, 1, Math.Max(1, totalSlots)).Value, Money.Create(1500, "INR").Value, hostId.Value, Now);

        var publish = dinner.Publish(CreateSnapshot(menuRef), menuIsActive: true, hostId.Value, Now);
        Assert.False(publish.IsError);
        return dinner;
    }

    private static MenuSnapshot CreateSnapshot(MenuRef menuRef) =>
        MenuSnapshot.Create(
            "Menu",
            "Italian",
            menuRef.MenuId,
            menuRef.MenuVersion,
            Now,
            new[] { new MenuSectionSnapshot("Main", "MAIN", null, 1, new[] { new MenuItemSnapshot("Pasta", "desc", 1, Array.Empty<string>(), Array.Empty<string>(), "MILD") }) }).Value;
}
