namespace BlaBlaDinner.Contracts.Admin;

/// <summary>Compact status result for moderation transitions, matching the public contract.</summary>
public record AdminUserStatusResponse(Guid Id, string Status);

public record AdminReviewStatusResponse(Guid Id, string Status);
