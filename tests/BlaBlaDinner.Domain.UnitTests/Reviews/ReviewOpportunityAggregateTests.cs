using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.Events;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Domain.UnitTests.Reviews;

public class ReviewOpportunityAggregateTests
{
    private static readonly DateTime Now = ReviewTestData.Now;

    [Fact]
    public void Open_WithAttendance_CreatesGuestAndHostSlotsAndEvent()
    {
        var opportunity = ReviewTestData.OpenOpportunity(
            out var guestId,
            out var hostId,
            out var dinnerId,
            out var menuId);

        Assert.Equal(4, opportunity.Slots.Count);
        Assert.All(opportunity.Slots, slot => Assert.Equal(SlotStatus.Open, slot.Status));
        Assert.Equal(3, opportunity.Slots.Count(slot => slot.Reviewer.UserId == guestId));
        Assert.Equal(1, opportunity.Slots.Count(slot => slot.Reviewer.UserId == hostId));
        Assert.Equal(SubjectType.Dinner, opportunity.Slots.Single(s => s.Subject.Id == dinnerId).Subject.Type);
        Assert.Equal(SubjectType.Menu, opportunity.Slots.Single(s => s.Subject.Id == menuId).Subject.Type);
        Assert.Equal(SlotStatus.Open, opportunity.Slots.Single(s => s.Subject.Type == SubjectType.Guest).Status);
        Assert.Equal(1, opportunity.Version);
        Assert.Equal(Now, opportunity.CreatedAtUtc);
        Assert.Equal(Now.AddDays(ReviewWindow.DefaultDurationDays), opportunity.Window.ClosesAtUtc);

        var evt = Assert.IsType<ReviewOpportunityOpened>(Assert.Single(opportunity.DomainEvents));
        Assert.Equal(opportunity.Id.Value, evt.AggregateId);
        Assert.Equal(4, evt.Subjects.Count);
        Assert.Equal(Now, evt.OpensAtUtc);
        Assert.Equal(opportunity.Window.ClosesAtUtc, evt.ClosesAtUtc);
        Assert.Equal(1, evt.AggregateVersion);
    }

    [Fact]
    public void Open_AfterNoShow_GrantsOnlyGuestReviewSlots()
    {
        var opportunity = ReviewTestData.OpenOpportunity(out var guestId, out _, out _, out _, attended: false);

        Assert.Equal(3, opportunity.Slots.Count);
        Assert.All(opportunity.Slots, slot => Assert.Equal(guestId, slot.Reviewer.UserId));
        Assert.DoesNotContain(opportunity.Slots, slot => slot.Subject.Type == SubjectType.Guest);
    }

    [Fact]
    public void Open_WithInvalidWindowDays_ReturnsInvalid()
    {
        var result = ReviewOpportunity.Open(
            BookingId.Create(Guid.NewGuid()).Value,
            DinnerId.Create(Guid.NewGuid()).Value,
            HostId.Create(Guid.NewGuid()).Value,
            GuestId.Create(Guid.NewGuid()).Value,
            MenuId.Create(Guid.NewGuid()).Value,
            attended: true,
            Now,
            Now,
            windowDays: 0);

        Assert.Equal("Review.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void Open_WithEmptyBookingId_ReturnsInvalid()
    {
        var result = ReviewOpportunity.Open(
            BookingId.Rehydrate(Guid.Empty),
            DinnerId.Create(Guid.NewGuid()).Value,
            HostId.Create(Guid.NewGuid()).Value,
            GuestId.Create(Guid.NewGuid()).Value,
            MenuId.Create(Guid.NewGuid()).Value,
            attended: true,
            Now,
            Now);

        Assert.Equal("Review.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void ConsumeSlot_ByDesignatedReviewer_CompletesSlotWithoutNewEvent()
    {
        var opportunity = ReviewTestData.OpenOpportunity(out var guestId, out _, out _, out _);
        var slot = opportunity.Slots.Single(s => s.Subject.Type == SubjectType.Dinner);
        var reviewId = ReviewId.CreateUnique();

        var result = opportunity.ConsumeSlot(slot.Id, guestId, reviewId, Now.AddDays(1));

        Assert.False(result.IsError);
        Assert.Equal(SlotStatus.Completed, slot.Status);
        Assert.Equal(reviewId, slot.ReviewId);
        Assert.Equal(Now.AddDays(1), slot.CompletedAtUtc);
        Assert.Equal(2, opportunity.Version);
        Assert.Equal(Now.AddDays(1), opportunity.UpdatedAtUtc);
        Assert.IsType<ReviewOpportunityOpened>(Assert.Single(opportunity.DomainEvents));
    }

    [Fact]
    public void ConsumeSlot_WithUnknownSlotId_ReturnsSlotNotFound()
    {
        var opportunity = ReviewTestData.OpenOpportunity(out _, out _, out _, out _);

        var result = opportunity.ConsumeSlot(SlotId.CreateUnique(), Guid.NewGuid(), ReviewId.CreateUnique(), Now);

        Assert.Equal("Review.SlotNotFound", result.FirstError.Code);
    }

    [Fact]
    public void ConsumeSlot_WithSameReviewId_IsIdempotentEvenWithMismatchedInputs()
    {
        var opportunity = ReviewTestData.OpenOpportunity(out var guestId, out _, out _, out _);
        var slot = opportunity.Slots.Single(s => s.Subject.Type == SubjectType.Dinner);
        var reviewId = ReviewId.CreateUnique();
        Assert.False(opportunity.ConsumeSlot(slot.Id, guestId, reviewId, Now.AddDays(1)).IsError);

        var duplicate = opportunity.ConsumeSlot(
            slot.Id, Guid.NewGuid(), reviewId, opportunity.Window.ClosesAtUtc.AddDays(1));

        Assert.False(duplicate.IsError);
        Assert.Equal(2, opportunity.Version);
    }

    [Fact]
    public void ConsumeSlot_WithDifferentReviewOnCompletedSlot_ReturnsSlotUnavailable()
    {
        var opportunity = ReviewTestData.OpenOpportunity(out var guestId, out _, out _, out _);
        var slot = opportunity.Slots.Single(s => s.Subject.Type == SubjectType.Dinner);
        Assert.False(opportunity.ConsumeSlot(slot.Id, guestId, ReviewId.CreateUnique(), Now.AddDays(1)).IsError);

        var result = opportunity.ConsumeSlot(slot.Id, guestId, ReviewId.CreateUnique(), Now.AddDays(2));

        Assert.Equal("Review.SlotUnavailable", result.FirstError.Code);
    }

    [Fact]
    public void ConsumeSlot_AfterWindowCloses_ReturnsWindowClosed()
    {
        var opportunity = ReviewTestData.OpenOpportunity(
            out var guestId, out _, out _, out _, completedAtUtc: Now.AddDays(-2), windowDays: 1);
        var slot = opportunity.Slots[0];

        var result = opportunity.ConsumeSlot(slot.Id, guestId, ReviewId.CreateUnique(), Now);

        Assert.Equal("Review.WindowClosed", result.FirstError.Code);
        Assert.True(slot.IsOpen);
    }

    [Fact]
    public void ConsumeSlot_AtWindowCloseBoundary_IsAllowed()
    {
        var opportunity = ReviewTestData.OpenOpportunity(out var guestId, out _, out _, out _, windowDays: 1);
        var slot = opportunity.Slots[0];

        var result = opportunity.ConsumeSlot(slot.Id, guestId, ReviewId.CreateUnique(), opportunity.Window.ClosesAtUtc);

        Assert.False(result.IsError);
        Assert.Equal(SlotStatus.Completed, slot.Status);
    }

    [Fact]
    public void ConsumeSlot_ByWrongReviewer_ReturnsReviewerMismatch()
    {
        var opportunity = ReviewTestData.OpenOpportunity(out _, out var hostId, out _, out _);
        var slot = opportunity.Slots.Single(s => s.Subject.Type == SubjectType.Dinner);

        var result = opportunity.ConsumeSlot(slot.Id, hostId, ReviewId.CreateUnique(), Now.AddDays(1));

        Assert.Equal("Review.ReviewerMismatch", result.FirstError.Code);
        Assert.True(slot.IsOpen);
    }

    [Fact]
    public void ExpireSlots_BeforeWindowCloses_DoesNothing()
    {
        var opportunity = ReviewTestData.OpenOpportunity(out _, out _, out _, out _);
        var version = opportunity.Version;

        opportunity.ExpireSlots(opportunity.Window.ClosesAtUtc);

        Assert.Equal(version, opportunity.Version);
        Assert.IsType<ReviewOpportunityOpened>(Assert.Single(opportunity.DomainEvents));
        Assert.All(opportunity.Slots, slot => Assert.True(slot.IsOpen));
    }

    [Fact]
    public void ExpireSlots_AfterWindowCloses_ExpiresOpenSlotsAndRaisesOneEventPerSlot()
    {
        var opportunity = ReviewTestData.OpenOpportunity(out var guestId, out _, out _, out _, windowDays: 1);
        var consumed = opportunity.Slots.Single(s => s.Subject.Type == SubjectType.Menu);
        Assert.False(opportunity.ConsumeSlot(
            consumed.Id, guestId, ReviewId.CreateUnique(), Now.AddHours(1)).IsError);
        opportunity.PullDomainEvents();
        var version = opportunity.Version;

        opportunity.ExpireSlots(opportunity.Window.ClosesAtUtc.AddTicks(1));

        Assert.Equal(version + 1, opportunity.Version);
        Assert.Equal(SlotStatus.Completed, consumed.Status);
        Assert.Equal(3, opportunity.Slots.Count(slot => slot.Status == SlotStatus.Expired));
        var events = opportunity.DomainEvents.Cast<ReviewOpportunitySlotExpired>().ToList();
        Assert.Equal(3, events.Count);
        Assert.Equal(opportunity.Id.Value, events[0].AggregateId);
        Assert.All(events, evt => Assert.Equal(version + 1, evt.AggregateVersion));

        opportunity.ExpireSlots(opportunity.Window.ClosesAtUtc.AddDays(1));
        Assert.Equal(version + 1, opportunity.Version);
        Assert.Equal(3, opportunity.DomainEvents.Count);
    }

    [Fact]
    public void PullDomainEvents_ReturnsEventsAndClearsBuffer()
    {
        var opportunity = ReviewTestData.OpenOpportunity(out _, out _, out _, out _);

        var events = opportunity.PullDomainEvents();

        Assert.IsType<ReviewOpportunityOpened>(Assert.Single(events));
        Assert.Empty(opportunity.DomainEvents);
    }

    [Fact]
    public void Rehydrate_RestoresStateWithoutRaisingEvents()
    {
        var opportunity = ReviewTestData.OpenOpportunity(out _, out _, out _, out _);

        var restored = ReviewOpportunity.Rehydrate(
            opportunity.Id,
            opportunity.BookingId,
            opportunity.DinnerId,
            opportunity.HostId,
            opportunity.GuestId,
            opportunity.MenuId,
            opportunity.Window,
            opportunity.Slots,
            version: 9,
            createdAtUtc: Now.AddDays(-1),
            updatedAtUtc: Now.AddDays(1));

        Assert.Equal(9, restored.Version);
        Assert.Equal(Now.AddDays(-1), restored.CreatedAtUtc);
        Assert.Equal(Now.AddDays(1), restored.UpdatedAtUtc);
        Assert.Equal(opportunity.Slots.Count, restored.Slots.Count);
        Assert.Empty(restored.DomainEvents);
    }
}
