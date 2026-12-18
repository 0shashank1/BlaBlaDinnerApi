using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

namespace BlaBlaDinner.Application.Authentication.Common;

/// <summary>
/// Opaque refresh token issued to the client. Only <see cref="Hash"/> is stored on the session.
/// </summary>
public record RefreshToken(string Value, string Hash, DateTime ExpiresAtUtc);

/// <summary>Claims recovered from a valid refresh token.</summary>
public record RefreshTokenPrincipal(UserId UserId, SessionId SessionId, DateTime ExpiresAtUtc);
