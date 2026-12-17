using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.Entities;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Domain.UnitTests.Reviews;

public class ReviewOpportunityValueObjectTests
{
    private static readonly DateTime Now = ReviewTestData.Now;

    [Fact]
    public void ReviewWindow_Create_DefaultsTo14DaysAndNormalizesToUtc()
    {
        var localOpen = new DateTime(2026, 2, 1, 15, 30, 0, DateTimeKind.Local);

        var result = ReviewWindow.Create(localOpen);

        Assert.False(result.IsError);
        Assert.Equal(DateTimeKind.Utc, result.Value.OpensAtUtc.Kind);
        Assert.Equal(localOpen.ToUniversalTime(), result.Value.OpensAtUtc);
        Assert.Equal(
            result.Value.OpensAtUtc.AddDays(ReviewWindow.DefaultDurationDays),
            result.Value.ClosesAtUtc);
    }

    [Fact]
    public void ReviewWindow_Create_WithNonPositiveDuration_ReturnsInvalid()
    {
        var result = ReviewWindow.Create(Now, 0);

        Assert.True(result.IsError);
        Assert.Equal("Review.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void ReviewWindow_Rehydrate_RequiresEndAfterStart()
    {
        var equal = ReviewWindow.Rehydrate(Now, Now);
        var before = ReviewWindow.Rehydrate(Now, Now.AddTicks(-1));
        var valid = ReviewWindow.Rehydrate(Now, Now.AddDays(7));

        Assert.Equal("Review.Invalid", equal.FirstError.Code);
        Assert.Equal("Review.Invalid", before.FirstError.Code);
        Assert.False(valid.IsError);
        Assert.Equal(Now, valid.Value.OpensAtUtc);
    }

    [Fact]
    public void ReviewWindow_IsOpen_UsesInclusiveCloseBoundary()
    {
        var window = ReviewWindow.Create(Now, 7).Value;

        Assert.True(window.IsOpen(window.ClosesAtUtc.AddTicks(-1)));
        Assert.True(window.IsOpen(window.ClosesAtUtc));
        Assert.False(window.IsOpen(window.ClosesAtUtc.AddTicks(1)));
    }

    [Fact]
    public void OpportunityIds_Create_UsesBookingIdAndValidatesUniqueSlotId()
    {
        var bookingId = Guid.NewGuid();

        var opportunityId = OpportunityId.Create(bookingId);
        var rehydrated = OpportunityId.Rehydrate(bookingId);
        var slotId = SlotId.CreateUnique();

        Assert.False(opportunityId.IsError);
        Assert.Equal(bookingId, opportunityId.Value.Value);
        Assert.Equal(opportunityId.Value, rehydrated);
        Assert.Equal(bookingId.ToString(), opportunityId.Value.ToString());
        Assert.NotEqual(Guid.Empty, slotId.Value);
        Assert.Equal(slotId, SlotId.Rehydrate(slotId.Value));
        Assert.Equal("Review.Invalid", OpportunityId.Create(Guid.Empty).FirstError.Code);
        Assert.Equal("Review.Invalid", SlotId.Create(Guid.Empty).FirstError.Code);
    }

    [Fact]
    public void ReviewSlot_OpenConsumeAndExpire_FollowSingleUseLifecycle()
    {
        var reviewer = ReviewerRef.Create(Guid.NewGuid(), ReviewerRole.Guest).Value;
        var subject = SubjectRef.Create(SubjectType.Dinner, Guid.NewGuid()).Value;
        var slot = ReviewSlot.Open(reviewer, subject);

        Assert.Equal(SlotStatus.Open, slot.Status);
        Assert.True(slot.IsOpen);
        Assert.Null(slot.ReviewId);
        Assert.Null(slot.CompletedAtUtc);

        var reviewId = ReviewId.CreateUnique();
        slot.Consume(reviewId, Now.AddDays(1));

        Assert.Equal(SlotStatus.Completed, slot.Status);
        Assert.False(slot.IsOpen);
        Assert.Equal(reviewId, slot.ReviewId);
        Assert.Equal(Now.AddDays(1), slot.CompletedAtUtc);
        Assert.False(slot.Expire());

        var expired = ReviewSlot.Open(reviewer, subject);
        Assert.True(expired.Expire());
        Assert.Equal(SlotStatus.Expired, expired.Status);
        Assert.False(expired.Expire());
    }

    [Fact]
    public void ReviewSlot_Rehydrate_PreservesCompletedState()
    {
        var reviewer = ReviewerRef.Create(Guid.NewGuid(), ReviewerRole.Host).Value;
        var subject = SubjectRef.Create(SubjectType.Guest, Guid.NewGuid()).Value;
        var slotId = SlotId.CreateUnique();
        var reviewId = ReviewId.CreateUnique();

        var slot = ReviewSlot.Rehydrate(slotId, reviewer, subject, SlotStatus.Completed, reviewId, Now);

        Assert.Equal(slotId, slot.Id);
        Assert.Equal(reviewer, slot.Reviewer);
        Assert.Equal(subject, slot.Subject);
        Assert.Equal(SlotStatus.Completed, slot.Status);
        Assert.Equal(reviewId, slot.ReviewId);
        Assert.Equal(Now, slot.CompletedAtUtc);
    }

    [Fact]
    public void Distribution_AddAndRemove_ReturnNewSnapshotsAndRejectUnderflow()
    {
        var empty = Distribution.Empty;

        var added = empty.Add(4).Value;

        Assert.Equal(0, empty.Count);
        Assert.Equal(1, added.Count);
        Assert.Equal(4, added.Sum);
        Assert.Equal(1, added[4]);
        Assert.Equal(added, empty.Add(4).Value);

        var removed = added.Remove(4).Value;
        Assert.Equal(Distribution.Empty, removed);
        Assert.Equal("Review.DistributionUnderflow", removed.Remove(4).FirstError.Code);
        Assert.Equal("Review.Invalid", empty.Add(0).FirstError.Code);
        Assert.Equal("Review.Invalid", empty.Remove(6).FirstError.Code);
    }

    [Fact]
    public void Distribution_Replace_MovesOneBucketToAnother()
    {
        var distribution = Distribution.Rehydrate(1, 0, 2, 0, 0).Value;

        var result = distribution.Replace(3, 5);

        Assert.False(result.IsError);
        Assert.Equal(3, result.Value.Count);
        Assert.Equal(9, result.Value.Sum);
        Assert.Equal(1, result.Value[1]);
        Assert.Equal(1, result.Value[3]);
        Assert.Equal(1, result.Value[5]);
        Assert.Equal(distribution, Distribution.Rehydrate(1, 0, 2, 0, 0).Value);
    }

    [Fact]
    public void Distribution_RehydrateAndBuckets_ExposeAllFiveScores()
    {
        var valid = Distribution.Rehydrate(0, 1, 0, 2, 1);
        var invalid = Distribution.Rehydrate(0, -1, 0, 0, 0);

        Assert.False(valid.IsError);
        Assert.Equal(4, valid.Value.Count);
        Assert.Equal(2 * 1 + 4 * 2 + 5 * 1, valid.Value.Sum);
        Assert.Equal(
            new[] { 0, 1, 0, 2, 1 },
            valid.Value.Buckets.Select(pair => pair.Value).ToArray());
        Assert.Equal(
            new[] { 1, 2, 3, 4, 5 },
            valid.Value.Buckets.Select(pair => pair.Key).ToArray());
        Assert.Equal("Review.Invalid", invalid.FirstError.Code);
    }

    [Fact]
    public void SummaryId_Create_UsesCompositeSubjectIdentity()
    {
        var subjectId = Guid.NewGuid();
        var id = SummaryId.Create(SubjectType.Menu, subjectId);

        Assert.False(id.IsError);
        Assert.Equal(SubjectType.Menu, id.Value.Subject.Type);
        Assert.Equal(subjectId, id.Value.Subject.Id);
        Assert.Equal($"MENU#{subjectId}", id.Value.Value);
        Assert.Equal(id.Value, SummaryId.Rehydrate(id.Value.Subject));
        Assert.NotEqual(
            id.Value,
            SummaryId.Create(SubjectType.Host, subjectId).Value);
        Assert.Equal("Review.Invalid", SummaryId.Create(SubjectType.Dinner, Guid.Empty).FirstError.Code);
    }
}
