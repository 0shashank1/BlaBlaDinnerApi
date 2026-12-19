namespace BlaBlaDinner.Contracts.Admin;

/// <summary>Moderation explanations are required so every admin transition has an audit reason.</summary>
public record SuspendUserRequest(string Reason);

public record HideReviewRequest(string Reason);
