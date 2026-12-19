namespace BlaBlaDinner.Contracts.Admin;

/// <summary>Moderation explanations are required so every admin transition has an audit reason.</summary>
public record SuspendUserRequest(string Reason);

public record HideReviewRequest(string Reason);

/// <summary>Optional audit reason for granting the ADMIN role.</summary>
public record GrantAdminRoleRequest(string? Reason);

/// <summary>Optional audit reason for host verification transitions.</summary>
public record AdminHostVerificationRequest(string? Reason);
