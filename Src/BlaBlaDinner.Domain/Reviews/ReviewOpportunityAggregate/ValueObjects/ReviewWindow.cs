using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;

/// <summary>
/// I-REV-3: opens at booking completion and closes 14 days later (configurable).
/// I-REV-2: a slot may be consumed only while now ≤ closesAt.
/// </summary>
public sealed class ReviewWindow : ValueObject
{
    public const int DefaultDurationDays = 14;

    public DateTime OpensAtUtc { get; }
    public DateTime ClosesAtUtc { get; }

    private ReviewWindow(DateTime opensAtUtc, DateTime closesAtUtc)
    {
        OpensAtUtc = opensAtUtc;
        ClosesAtUtc = closesAtUtc;
    }

    public static ReviewWindow Create(DateTime opensAtUtc, int durationDays = DefaultDurationDays)
    {
        if (durationDays < 1)
        {
            throw new ArgumentException("Review window duration must be at least one day.", nameof(durationDays));
        }

        return new ReviewWindow(opensAtUtc.ToUniversalTime(), opensAtUtc.ToUniversalTime().AddDays(durationDays));
    }

    public static ReviewWindow Rehydrate(DateTime opensAtUtc, DateTime closesAtUtc)
    {
        if (closesAtUtc <= opensAtUtc)
        {
            throw new ArgumentException("closesAt must be after opensAt.", nameof(closesAtUtc));
        }

        return new ReviewWindow(opensAtUtc.ToUniversalTime(), closesAtUtc.ToUniversalTime());
    }

    public bool IsOpen(DateTime utcNow) => utcNow <= ClosesAtUtc;

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return OpensAtUtc;
        yield return ClosesAtUtc;
    }
}
