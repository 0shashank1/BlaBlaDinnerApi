using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.Entities;

/// <summary>
/// One review right granted by a completed booking. OPEN → COMPLETED | EXPIRED.
/// </summary>
public sealed class ReviewSlot : Entity<SlotId>
{
    public ReviewerRef Reviewer { get; } = default!;
    public SubjectRef Subject { get; } = default!;
    public SlotStatus Status { get; private set; } = default!;
    public ReviewId? ReviewId { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    private ReviewSlot() { }

    private ReviewSlot(
        SlotId id,
        ReviewerRef reviewer,
        SubjectRef subject,
        SlotStatus status,
        ReviewId? reviewId,
        DateTime? completedAtUtc) : base(id)
    {
        Reviewer = reviewer;
        Subject = subject;
        Status = status;
        ReviewId = reviewId;
        CompletedAtUtc = completedAtUtc;
    }

    public static ReviewSlot Open(ReviewerRef reviewer, SubjectRef subject) =>
        new(SlotId.CreateUnique(), reviewer, subject, SlotStatus.Open, null, null);

    public static ReviewSlot Rehydrate(
        SlotId id,
        ReviewerRef reviewer,
        SubjectRef subject,
        SlotStatus status,
        ReviewId? reviewId,
        DateTime? completedAtUtc) =>
        new(id, reviewer, subject, status, reviewId, completedAtUtc);

    public bool IsOpen => Status == SlotStatus.Open;

    public void Consume(ReviewId reviewId, DateTime utcNow)
    {
        Status = SlotStatus.Completed;
        ReviewId = reviewId;
        CompletedAtUtc = utcNow;
    }

    public bool Expire()
    {
        if (!IsOpen)
        {
            return false;
        }

        Status = SlotStatus.Expired;
        return true;
    }
}
