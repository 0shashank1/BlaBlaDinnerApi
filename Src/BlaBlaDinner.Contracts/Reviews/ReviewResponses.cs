namespace BlaBlaDinner.Contracts.Reviews;

public record ReviewSubjectResponse(string Type, Guid Id);

public record CriterionScoreResponse(string Criterion, int Score);

public record ReviewerResponse(Guid UserId, string Role);

public record ReviewResponse(
    Guid Id,
    Guid BookingId,
    ReviewSubjectResponse Subject,
    int Overall,
    IReadOnlyList<CriterionScoreResponse> Criteria,
    string? Title,
    string Body,
    string Status,
    ReviewReplyResponse? Reply,
    int Version,
    DateTime SubmittedAtUtc,
    DateTime EditableUntilUtc);

public record ReviewReplyResponse(string Body, DateTime RepliedAtUtc);

public record ReviewListResponse(IReadOnlyList<ReviewResponse> Items, PageResponse Page);

public record PageResponse(string? NextCursor, int Limit);

public record ReviewOpportunityListResponse(
    IReadOnlyList<ReviewOpportunityResponse> Items);

public record ReviewOpportunityResponse(
    Guid BookingId,
    ReviewWindowResponse ReviewWindow,
    IReadOnlyList<ReviewSlotResponse> Slots);

public record ReviewWindowResponse(DateTime OpensAt, DateTime ClosesAt);

public record ReviewSlotResponse(
    Guid SlotId,
    ReviewerResponse Reviewer,
    ReviewSubjectResponse Subject,
    string Status,
    Guid? ReviewId);

public record ReviewReportResponse(Guid ReviewId, bool Reported);
