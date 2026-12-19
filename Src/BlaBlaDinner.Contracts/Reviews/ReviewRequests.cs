namespace BlaBlaDinner.Contracts.Reviews;

/// <summary>Identity-only subject reference; type is one of DINNER/HOST/MENU/GUEST.</summary>
public record ReviewSubjectRequest(string Type, Guid Id);

public record CriterionScoreRequest(string Criterion, int Score);

public record SubmitReviewRequest(
    Guid BookingId,
    Guid SlotId,
    ReviewSubjectRequest Subject,
    int Overall,
    List<CriterionScoreRequest>? Criteria,
    string? Title,
    string Body);

public record EditReviewRequest(
    int Overall,
    List<CriterionScoreRequest>? Criteria,
    string? Title,
    string Body);

public record ReplyToReviewRequest(string Body);

public record ReportReviewRequest(string Reason);
