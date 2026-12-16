using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;

/// <summary>A user report that feeds moderation; it does not change the rating.</summary>
public sealed class ReviewReport : ValueObject
{
    public Guid ReporterId { get; }
    public string Reason { get; }
    public DateTime ReportedAtUtc { get; }

    private ReviewReport(Guid reporterId, string reason, DateTime reportedAtUtc)
    {
        ReporterId = reporterId;
        Reason = reason;
        ReportedAtUtc = reportedAtUtc;
    }

    public static ReviewReport Create(Guid reporterId, string reason, DateTime reportedAtUtc)
    {
        if (reporterId == Guid.Empty)
        {
            throw new ArgumentException("Reporter id is required.", nameof(reporterId));
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Report reason is required.", nameof(reason));
        }

        return new ReviewReport(reporterId, reason.Trim(), reportedAtUtc);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return ReporterId;
        yield return Reason;
        yield return ReportedAtUtc;
    }
}
