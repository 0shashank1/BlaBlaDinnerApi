using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.Events;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate.Events;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;

/// <summary>
/// Derived rating statistics for one Subject. Eventually consistent with Review (P15) and
/// rebuildable by replaying published reviews. I-REV-11 makes every update idempotent per
/// (reviewId, reviewVersion) so at-least-once delivery cannot double-count.
/// </summary>
public sealed class RatingSummary : AggregateRoot<SummaryId>
{
    private readonly HashSet<string> _processedReviewKeys = [];
    private readonly List<DomainEvent> _domainEvents = [];

    private RatingSummary() { }

    private RatingSummary(
        SummaryId id,
        Distribution distribution,
        IEnumerable<string> processedReviewKeys,
        int version,
        DateTime updatedAtUtc) : base(id)
    {
        Distribution = distribution;
        foreach (var key in processedReviewKeys)
        {
            _processedReviewKeys.Add(key);
        }

        Version = version;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Distribution Distribution { get; private set; } = default!;

    /// <summary>I-REV-10: always derived from the distribution, never persisted independently.</summary>
    public int Count => Distribution.Count;

    public int Sum => Distribution.Sum;

    public decimal Average => Count == 0
        ? 0m
        : Math.Round((decimal)Sum / Count, 2, MidpointRounding.AwayFromZero);

    public int Version { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public IReadOnlyCollection<string> ProcessedReviewKeys => _processedReviewKeys;
    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public static RatingSummary Create(SubjectRef subject, DateTime utcNow) =>
        new(SummaryId.Create(subject.Type, subject.Id), Distribution.Empty, [], version: 1, utcNow);

    /// <summary>Reconstitutes state for a repository. Raises no events.</summary>
    public static RatingSummary Rehydrate(
        SummaryId id,
        Distribution distribution,
        IEnumerable<string> processedReviewKeys,
        int version,
        DateTime updatedAtUtc) =>
        new(id, distribution, processedReviewKeys, version, updatedAtUtc);

    /// <summary>ReviewSubmitted / ReviewRestored.</summary>
    public void Add(Guid reviewId, int reviewVersion, int score, DateTime utcNow)
    {
        if (!TryBegin(reviewId, reviewVersion))
        {
            return;
        }

        Distribution = Distribution.Add(score);
        Commit(utcNow);
    }

    /// <summary>ReviewHidden.</summary>
    public void Remove(Guid reviewId, int reviewVersion, int score, DateTime utcNow)
    {
        if (!TryBegin(reviewId, reviewVersion))
        {
            return;
        }

        Distribution = Distribution.Remove(score);
        Commit(utcNow);
    }

    /// <summary>ReviewEdited with a changed score. A no-op edit still records the inbox key.</summary>
    public void Replace(Guid reviewId, int reviewVersion, int oldScore, int newScore, DateTime utcNow)
    {
        if (!TryBegin(reviewId, reviewVersion))
        {
            return;
        }

        if (oldScore == newScore)
        {
            return;
        }

        Distribution = Distribution.Replace(oldScore, newScore);
        Commit(utcNow);
    }

    public IReadOnlyList<DomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToList();
        _domainEvents.Clear();
        return events;
    }

    private bool TryBegin(Guid reviewId, int reviewVersion)
    {
        if (reviewId == Guid.Empty)
        {
            throw new ArgumentException("Review id is required.", nameof(reviewId));
        }

        if (reviewVersion < 1)
        {
            throw new ArgumentException("Review version must be at least 1.", nameof(reviewVersion));
        }

        return _processedReviewKeys.Add($"{reviewId}:{reviewVersion}");
    }

    private void Commit(DateTime utcNow)
    {
        Version++;
        UpdatedAtUtc = utcNow;
        Raise(new RatingSummaryUpdated(
            Id.Subject.Id, Id.Subject.Type.Name, Count, Sum, Average, utcNow));
    }

    private void Raise(DomainEvent domainEvent)
    {
        domainEvent.AggregateVersion = Version;
        _domainEvents.Add(domainEvent);
    }
}
