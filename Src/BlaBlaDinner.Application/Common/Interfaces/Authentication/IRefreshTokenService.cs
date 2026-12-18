using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Application.Common.Interfaces.Authentication;

/// <summary>
/// Issues and validates self-describing, opaque refresh tokens. The token embeds the session id
/// so a rotated token can still be linked to its session family when reuse is detected.
/// </summary>
public interface IRefreshTokenService
{
    RefreshToken Generate(UserId userId, SessionId sessionId, DateTime expiresAtUtc);

    ErrorOr<RefreshTokenPrincipal> Validate(string token, DateTime utcNow);

    /// <summary>Constant-time comparison of a presented token with the hash stored on its session.</summary>
    bool VerifyHash(string token, string expectedHash);
}
