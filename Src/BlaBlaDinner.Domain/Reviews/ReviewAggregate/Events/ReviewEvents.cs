using BlaBlaDinner.Domain.Reviews.Events;

namespace BlaBlaDinner.Domain.Reviews.ReviewAggregate.Events;

public sealed record ReviewSubmitted : DomainEvent
{
    public ReviewSubmitted(
        Guid reviewId,
        Guid bookingId,
        string subjectType,
        Guid subjectId,
        int score,
        Guid authorId,
        DateTime occurredAtUtc)
    {
        AggregateId = reviewId;
        BookingId = bookingId;
        SubjectType = subjectType;
        SubjectId = subjectId;
        Score = score;
        AuthorId = authorId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid BookingId { get; init; }
    public string SubjectType { get; init; }
    public Guid SubjectId { get; init; }
    public int Score { get; init; }
    public Guid AuthorId { get; init; }
}

public sealed record ReviewEdited : DomainEvent
{
    public ReviewEdited(Guid reviewId, int oldScore, int newScore, DateTime occurredAtUtc)
    {
        AggregateId = reviewId;
        OldScore = oldScore;
        NewScore = newScore;
        OccurredAtUtc = occurredAtUtc;
    }

    public int OldScore { get; init; }
    public int NewScore { get; init; }
}

public sealed record ReviewReplied : DomainEvent
{
    public ReviewReplied(Guid reviewId, Guid replyId, Guid authorId, DateTime occurredAtUtc)
    {
        AggregateId = reviewId;
        ReplyId = replyId;
        AuthorId = authorId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid ReplyId { get; init; }
    public Guid AuthorId { get; init; }
}

public sealed record ReviewReported : DomainEvent
{
    public ReviewReported(Guid reviewId, Guid reporterId, string reason, DateTime occurredAtUtc)
    {
        AggregateId = reviewId;
        ReporterId = reporterId;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid ReporterId { get; init; }
    public string Reason { get; init; }
}

public sealed record ReviewHidden : DomainEvent
{
    public ReviewHidden(
        Guid reviewId, Guid moderatorId, int score, DateTime occurredAtUtc, string? reason = null)
    {
        AggregateId = reviewId;
        ModeratorId = moderatorId;
        Score = score;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid ModeratorId { get; init; }
    public int Score { get; init; }

    /// <summary>Moderator explanation, carried on the event for the future outbox/audit pipeline.</summary>
    public string? Reason { get; init; }
}

public sealed record ReviewRestored : DomainEvent
{
    public ReviewRestored(
        Guid reviewId, Guid moderatorId, int score, DateTime occurredAtUtc, string? reason = null)
    {
        AggregateId = reviewId;
        ModeratorId = moderatorId;
        Score = score;
        Reason = reason;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid ModeratorId { get; init; }
    public int Score { get; init; }
    public string? Reason { get; init; }
}
