using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate.Events;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Domain.UnitTests.Reviews;

public class RatingSummaryAggregateTests
{
    private static readonly DateTime Now = ReviewTestData.Now;

    [Fact]
    public void Create_StartsWithEmptyDistributionAndNoEvents()
    {
        var summary = ReviewTestData.CreateSummary(out var subject);

        Assert.Equal(subject.Type, summary.Id.Subject.Type);
        Assert.Equal(subject.Id, summary.Id.Subject.Id);
        Assert.Equal(0, summary.Count);
        Assert.Equal(0, summary.Sum);
        Assert.Equal(0m, summary.Average);
        Assert.Equal(1, summary.Version);
        Assert.Equal(Now, summary.UpdatedAtUtc);
        Assert.Empty(summary.ProcessedReviewKeys);
        Assert.Empty(summary.DomainEvents);
    }

    [Fact]
    public void Add_UpdatesDistributionAndRaisesSummaryUpdatedEvent()
    {
        var summary = ReviewTestData.CreateSummary(out var subject);
        var reviewId = Guid.NewGuid();

        var result = summary.Add(reviewId, reviewVersion: 1, score: 4, utcNow: Now.AddHours(1));

        Assert.False(result.IsError);
        Assert.Equal(1, summary.Count);
        Assert.Equal(4, summary.Sum);
        Assert.Equal(4m, summary.Average);
        Assert.Equal(1, summary.Distribution[4]);
        Assert.Equal(2, summary.Version);
        Assert.Equal(Now.AddHours(1), summary.UpdatedAtUtc);
        Assert.Equal($"{reviewId}:1", Assert.Single(summary.ProcessedReviewKeys));
        var evt = Assert.IsType<RatingSummaryUpdated>(Assert.Single(summary.DomainEvents));
        Assert.Equal(subject.Id, evt.AggregateId);
        Assert.Equal("HOST", evt.SubjectType);
        Assert.Equal(1, evt.Count);
        Assert.Equal(4, evt.Sum);
        Assert.Equal(4m, evt.Average);
        Assert.Equal(2, evt.AggregateVersion);
    }

    [Fact]
    public void Add_WithDuplicateReviewKey_IsNoOpButVersionCountsSeparately()
    {
        var summary = ReviewTestData.CreateSummary(out _);
        var reviewId = Guid.NewGuid();

        Assert.False(summary.Add(reviewId, 1, 5, Now.AddHours(1)).IsError);
        Assert.False(summary.Add(reviewId, 1, 5, Now.AddHours(2)).IsError);
        Assert.False(summary.Add(reviewId, 2, 3, Now.AddHours(3)).IsError);

        Assert.Equal(2, summary.Count);
        Assert.Equal(8, summary.Sum);
        Assert.Equal(3, summary.Version);
        Assert.Equal(2, summary.ProcessedReviewKeys.Count);
    }

    [Fact]
    public void Add_WithInvalidReviewIdentity_ReturnsInvalidWithoutRecordingKey()
    {
        var emptyId = ReviewTestData.CreateSummary(out _);
        var zeroVersion = ReviewTestData.CreateSummary(out _);

        var emptyIdResult = emptyId.Add(Guid.Empty, 1, 4, Now.AddHours(1));
        var zeroVersionResult = zeroVersion.Add(Guid.NewGuid(), 0, 4, Now.AddHours(1));

        Assert.Equal("Review.Invalid", emptyIdResult.FirstError.Code);
        Assert.Equal("Review.Invalid", zeroVersionResult.FirstError.Code);
        Assert.Empty(emptyId.ProcessedReviewKeys);
        Assert.Empty(zeroVersion.ProcessedReviewKeys);
        Assert.Equal(0, emptyId.Count);
        Assert.Equal(0, zeroVersion.Count);
    }

    [Fact]
    public void Add_WithInvalidScore_ReturnsInvalidAndRecordsInboxKey()
    {
        var summary = ReviewTestData.CreateSummary(out _);
        var reviewId = Guid.NewGuid();

        var result = summary.Add(reviewId, 1, 6, Now.AddHours(1));

        Assert.Equal("Review.Invalid", result.FirstError.Code);
        Assert.Equal($"{reviewId}:1", Assert.Single(summary.ProcessedReviewKeys));
        Assert.Equal(1, summary.Version);
        Assert.Empty(summary.DomainEvents);
    }

    [Fact]
    public void Average_RoundsToTwoDecimalsAwayFromZero()
    {
        var summary = ReviewTestData.CreateSummary(out _);

        foreach (var (index, score) in new[] { 1, 1, 2 }.Select((score, index) => (index, score)))
        {
            Assert.False(summary.Add(Guid.NewGuid(), index + 1, score, Now.AddHours(index)).IsError);
        }

        Assert.Equal(3, summary.Count);
        Assert.Equal(4, summary.Sum);
        Assert.Equal(1.33m, summary.Average);
        Assert.Equal(1.33m, Assert.IsType<RatingSummaryUpdated>(summary.DomainEvents.Last()).Average);
    }

    [Fact]
    public void Remove_DecrementsDistributionAndCanSignalUnderflow()
    {
        var summary = ReviewTestData.CreateSummary(out _);
        var id = Guid.NewGuid();

        Assert.False(summary.Add(id, 1, 2, Now.AddHours(1)).IsError);
        var result = summary.Remove(id, 2, 2, Now.AddHours(2));

        Assert.False(result.IsError);
        Assert.Equal(0, summary.Count);
        Assert.Equal(3, summary.Version);
        var evt = Assert.IsType<RatingSummaryUpdated>(summary.DomainEvents.Last());
        Assert.Equal(0, evt.Count);
        Assert.Equal(0m, evt.Average);

        var underflow = summary.Remove(Guid.NewGuid(), 1, 2, Now.AddHours(3));
        Assert.Equal("Review.DistributionUnderflow", underflow.FirstError.Code);
        Assert.Equal(3, summary.Version);
    }

    [Fact]
    public void Remove_WithDuplicateReviewKey_IsNoOp()
    {
        var summary = ReviewTestData.CreateSummary(out _);
        var id = Guid.NewGuid();
        Assert.False(summary.Add(id, 1, 3, Now.AddHours(1)).IsError);
        Assert.False(summary.Remove(id, 2, 3, Now.AddHours(2)).IsError);
        var version = summary.Version;
        var eventCount = summary.DomainEvents.Count;

        Assert.False(summary.Remove(id, 2, 3, Now.AddHours(3)).IsError);

        Assert.Equal(version, summary.Version);
        Assert.Equal(eventCount, summary.DomainEvents.Count);
    }

    [Fact]
    public void Replace_MovesScoreBetweenBucketsAndRaisesEvent()
    {
        var summary = ReviewTestData.CreateSummary(out _);
        var id = Guid.NewGuid();
        Assert.False(summary.Add(id, 1, 2, Now.AddHours(1)).IsError);
        summary.PullDomainEvents();

        var result = summary.Replace(id, 2, oldScore: 2, newScore: 5, utcNow: Now.AddHours(2));

        Assert.False(result.IsError);
        Assert.Equal(0, summary.Distribution[2]);
        Assert.Equal(1, summary.Distribution[5]);
        Assert.Equal(5, summary.Sum);
        Assert.Equal(5m, summary.Average);
        Assert.Equal(3, summary.Version);
        var evt = Assert.IsType<RatingSummaryUpdated>(Assert.Single(summary.DomainEvents));
        Assert.Equal(5, evt.Sum);
        Assert.Equal(2, summary.ProcessedReviewKeys.Count);
        Assert.Contains($"{id}:2", summary.ProcessedReviewKeys);
    }

    [Fact]
    public void Replace_WithUnchangedScore_MarksKeyProcessedButDoesNotCommit()
    {
        var summary = ReviewTestData.CreateSummary(out _);
        var id = Guid.NewGuid();
        Assert.False(summary.Add(id, 1, 4, Now.AddHours(1)).IsError);
        summary.PullDomainEvents();

        var result = summary.Replace(id, 2, oldScore: 4, newScore: 4, utcNow: Now.AddHours(2));

        Assert.False(result.IsError);
        Assert.Equal(2, summary.Version);
        Assert.Empty(summary.DomainEvents);
        Assert.Equal(2, summary.ProcessedReviewKeys.Count);
        Assert.Contains($"{id}:2", summary.ProcessedReviewKeys);
    }

    [Fact]
    public void Replace_WithDuplicateReviewKey_IsNoOp()
    {
        var summary = ReviewTestData.CreateSummary(out _);
        var id = Guid.NewGuid();
        Assert.False(summary.Add(id, 1, 1, Now.AddHours(1)).IsError);
        Assert.False(summary.Replace(id, 2, 1, 3, Now.AddHours(2)).IsError);
        var version = summary.Version;
        var sum = summary.Sum;

        Assert.False(summary.Replace(id, 2, 3, 5, Now.AddHours(3)).IsError);

        Assert.Equal(version, summary.Version);
        Assert.Equal(sum, summary.Sum);
    }

    [Fact]
    public void PullDomainEvents_ReturnsEventsAndClearsBuffer()
    {
        var summary = ReviewTestData.CreateSummary(out _);
        Assert.False(summary.Add(Guid.NewGuid(), 1, 5, Now.AddHours(1)).IsError);

        var events = summary.PullDomainEvents();

        Assert.IsType<RatingSummaryUpdated>(Assert.Single(events));
        Assert.Empty(summary.DomainEvents);
    }

    [Fact]
    public void Rehydrate_RestoresDistributionAndInboxWithoutEvents()
    {
        var summary = ReviewTestData.CreateSummary(out var subject);
        Assert.False(summary.Add(Guid.NewGuid(), 1, 5, Now.AddHours(1)).IsError);

        var restored = RatingSummary.Rehydrate(
            summary.Id,
            summary.Distribution,
            summary.ProcessedReviewKeys,
            version: 8,
            updatedAtUtc: Now.AddDays(1));

        Assert.Equal(subject.Id, restored.Id.Subject.Id);
        Assert.Equal(1, restored.Count);
        Assert.Equal(5, restored.Sum);
        Assert.Equal(8, restored.Version);
        Assert.Equal(Now.AddDays(1), restored.UpdatedAtUtc);
        Assert.Single(restored.ProcessedReviewKeys);
        Assert.Empty(restored.DomainEvents);
    }
}
