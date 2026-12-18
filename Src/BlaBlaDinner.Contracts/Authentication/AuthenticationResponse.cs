namespace BlaBlaDinner.Contracts.Authentication;

public record AuthenticationResponse(
    Guid Id,
    string Email,
    IReadOnlyList<string> Roles,
    string Token,
    string RefreshToken,
    DateTime ExpiresAt,
    DateTime RefreshTokenExpiresAt
);
