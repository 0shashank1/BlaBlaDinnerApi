using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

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

    public static ErrorOr<ReviewReport> Create(Guid reporterId, string reason, DateTime reportedAtUtc)
    {
        if (reporterId == Guid.Empty)
        {
            return Errors.Review.Invalid("Reporter id", "Reporter id is required.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Errors.Review.Required("Report reason");
        }

        return new ReviewReport(reporterId, reason.Trim(), reportedAtUtc);
    }

    public static ReviewReport Rehydrate(Guid reporterId, string reason, DateTime reportedAtUtc) =>
        new(reporterId, reason, reportedAtUtc);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return ReporterId;
        yield return Reason;
        yield return ReportedAtUtc;
    }
}
