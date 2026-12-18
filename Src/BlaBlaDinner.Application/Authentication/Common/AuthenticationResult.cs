using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;

namespace BlaBlaDinner.Application.Authentication.Common;

public record AuthenticationResult
(
    UserAccount User,
    string Token,
    string RefreshToken,
    DateTime TokenExpiresAtUtc,
    DateTime RefreshTokenExpiresAtUtc
);
