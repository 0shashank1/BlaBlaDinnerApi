using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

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

    public static ErrorOr<ReviewWindow> Create(
        DateTime opensAtUtc, int durationDays = DefaultDurationDays)
    {
        if (durationDays < 1)
        {
            return Errors.Review.Invalid(
                "Review window duration", "Review window duration must be at least one day.");
        }

        var start = opensAtUtc.ToUniversalTime();
        return new ReviewWindow(start, start.AddDays(durationDays));
    }

    public static ErrorOr<ReviewWindow> Rehydrate(DateTime opensAtUtc, DateTime closesAtUtc)
    {
        var start = opensAtUtc.ToUniversalTime();
        var end = closesAtUtc.ToUniversalTime();
        return end <= start
            ? Errors.Review.Invalid("Review window", "closesAt must be after opensAt.")
            : new ReviewWindow(start, end);
    }

    public bool IsOpen(DateTime utcNow) => utcNow <= ClosesAtUtc;

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return OpensAtUtc;
        yield return ClosesAtUtc;
    }
}
