using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.Events;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.Entities;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.Events;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Domain.Reviews.ReviewAggregate;

/// <summary>
/// One review by a participant about a DINNER, HOST, MENU or GUEST. Guards content, ownership,
/// one reply, the 48-hour edit window and moderation. Aggregated statistics are maintained by
/// RatingSummary from this aggregate's events — never synchronously.
/// </summary>
public sealed class Review : AggregateRoot<ReviewId>
{
    public const int EditWindowHours = 48;

    private readonly List<CriterionScore> _criteria = [];
    private readonly List<ReviewReport> _reports = [];
    private readonly List<DomainEvent> _domainEvents = [];

    private Review() { }

    private Review(
        ReviewId id,
        BookingId bookingId,
        DinnerId dinnerId,
        ReviewerRef author,
        SubjectRef subject,
        Guid subjectOwnerId,
        Rating rating,
        ReviewText text,
        ReviewStatus status,
        ReviewReply? reply,
        IEnumerable<ReviewReport> reports,
        DateTime submittedAtUtc,
        DateTime editableUntilUtc,
        int version,
        DateTime updatedAtUtc) : base(id)
    {
        BookingId = bookingId;
        DinnerId = dinnerId;
        Author = author;
        Subject = subject;
        SubjectOwnerId = subjectOwnerId;
        Rating = rating;
        Text = text;
        Status = status;
        Reply = reply;
        _reports.AddRange(reports);
        SubmittedAtUtc = submittedAtUtc;
        EditableUntilUtc = editableUntilUtc;
        Version = version;
        UpdatedAtUtc = updatedAtUtc;
    }

    public BookingId BookingId { get; private set; } = default!;
    public DinnerId DinnerId { get; private set; } = default!;
    public ReviewerRef Author { get; private set; } = default!;
    public SubjectRef Subject { get; private set; } = default!;
    public Guid SubjectOwnerId { get; private set; }
    public Rating Rating { get; private set; } = default!;
    public ReviewText Text { get; private set; } = default!;
    public ReviewStatus Status { get; private set; } = default!;
    public ReviewReply? Reply { get; private set; }
    public DateTime SubmittedAtUtc { get; private set; }
    public DateTime EditableUntilUtc { get; private set; }
    public int Version { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyList<ReviewReport> Reports => _reports.AsReadOnly();
    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// I-REV-5/I-REV-6: valid scores and no self-review. I-REV-4 (one review per booking+subject)
    /// is enforced by the repository's unique index, since it spans multiple aggregate instances.
    /// Reviews are published immediately in the MVP.
    /// </summary>
    public static Review Submit(
        ReviewId reviewId,
        BookingId bookingId,
        DinnerId dinnerId,
        ReviewerRef author,
        SubjectRef subject,
        Guid subjectOwnerId,
        RatingScore overall,
        IEnumerable<CriterionScore> criteria,
        ReviewText text,
        DateTime utcNow)
    {
        var rating = Rating.Create(subject.Type, overall, criteria);

        if (author.UserId == subjectOwnerId)
        {
            throw new InvalidOperationException("REVIEW_SELF_NOT_ALLOWED: author cannot review themselves.");
        }

        var review = new Review(
            reviewId, bookingId, dinnerId, author, subject, subjectOwnerId, rating, text,
            ReviewStatus.Published, null, [],
            utcNow, utcNow.AddHours(EditWindowHours), version: 1, utcNow);

        review.Raise(new ReviewSubmitted(
            reviewId.Value, bookingId.Value, subject.Type.Name, subject.Id,
            rating.Overall.Value, author.UserId, utcNow));
        return review;
    }

    /// <summary>Reconstitutes state for a repository. Raises no events.</summary>
    public static Review Rehydrate(
        ReviewId id,
        BookingId bookingId,
        DinnerId dinnerId,
        ReviewerRef author,
        SubjectRef subject,
        Guid subjectOwnerId,
        Rating rating,
        ReviewText text,
        ReviewStatus status,
        ReviewReply? reply,
        IEnumerable<ReviewReport> reports,
        DateTime submittedAtUtc,
        DateTime editableUntilUtc,
        int version,
        DateTime updatedAtUtc) =>
        new(id, bookingId, dinnerId, author, subject, subjectOwnerId, rating, text,
            status, reply, reports, submittedAtUtc, editableUntilUtc, version, updatedAtUtc);

    /// <summary>I-REV-8: author only, within 48 h, while PUBLISHED.</summary>
    public void Edit(
        RatingScore overall,
        IEnumerable<CriterionScore> criteria,
        ReviewText text,
        Guid authorId,
        DateTime utcNow)
    {
        EnsureAuthor(authorId);
        if (Status != ReviewStatus.Published)
        {
            throw new InvalidOperationException("REVIEW_NOT_EDITABLE: hidden reviews cannot be edited.");
        }

        if (utcNow > EditableUntilUtc)
        {
            throw new InvalidOperationException("REVIEW_EDIT_WINDOW_CLOSED: edits are allowed for 48 hours.");
        }

        var oldScore = Rating.Overall.Value;
        Rating = Rating.Create(Subject.Type, overall, criteria);
        Text = text;

        BumpVersion(utcNow);
        Raise(new ReviewEdited(Id.Value, oldScore, Rating.Overall.Value, utcNow));
    }

    /// <summary>I-REV-7: at most one reply, and only by the subject owner.</summary>
    public void ReplyToReview(Guid authorId, string body, DateTime utcNow)
    {
        if (authorId != SubjectOwnerId)
        {
            throw new InvalidOperationException("REVIEW_REPLY_FORBIDDEN: only the subject owner may reply.");
        }

        if (Reply is not null)
        {
            throw new InvalidOperationException("REVIEW_REPLY_EXISTS: a review has at most one reply.");
        }

        Reply = ReviewReply.Create(authorId, body, utcNow);
        BumpVersion(utcNow);
        Raise(new ReviewReplied(Id.Value, Reply.Id, authorId, utcNow));
    }

    public void Report(Guid reporterId, string reason, DateTime utcNow)
    {
        var report = ReviewReport.Create(reporterId, reason, utcNow);
        _reports.Add(report);

        BumpVersion(utcNow);
        Raise(new ReviewReported(Id.Value, reporterId, report.Reason, utcNow));
    }

    /// <summary>I-REV-9: hiding removes the score from RatingSummary (handled downstream).</summary>
    public void Hide(Guid moderatorId, DateTime utcNow)
    {
        if (Status == ReviewStatus.Hidden)
        {
            return;
        }

        Status = ReviewStatus.Hidden;
        BumpVersion(utcNow);
        Raise(new ReviewHidden(Id.Value, moderatorId, Rating.Overall.Value, utcNow));
    }

    public void Restore(Guid moderatorId, DateTime utcNow)
    {
        if (Status == ReviewStatus.Published)
        {
            return;
        }

        Status = ReviewStatus.Published;
        BumpVersion(utcNow);
        Raise(new ReviewRestored(Id.Value, moderatorId, Rating.Overall.Value, utcNow));
    }

    public IReadOnlyList<DomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToList();
        _domainEvents.Clear();
        return events;
    }

    private void EnsureAuthor(Guid authorId)
    {
        if (authorId != Author.UserId)
        {
            throw new InvalidOperationException("REVIEW_NOT_OWNED: only the author may edit a review.");
        }
    }

    private void BumpVersion(DateTime utcNow)
    {
        Version++;
        UpdatedAtUtc = utcNow;
    }

    private void Raise(DomainEvent domainEvent)
    {
        domainEvent.AggregateVersion = Version;
        _domainEvents.Add(domainEvent);
    }
}
