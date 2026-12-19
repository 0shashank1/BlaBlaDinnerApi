namespace BlaBlaDinner.Contracts.Admin;

/// <summary>Compact status result for moderation transitions, matching the public contract.</summary>
public record AdminUserStatusResponse(Guid Id, string Status);

public record AdminReviewStatusResponse(Guid Id, string Status);

/// <summary>Result of granting ADMIN, including the resulting role set for audit/confirmation.</summary>
public record AdminUserRolesResponse(Guid Id, IReadOnlyList<string> Roles);

/// <summary>Result of a host verification transition.</summary>
public record AdminHostVerificationResponse(Guid Id, string VerificationStatus);
