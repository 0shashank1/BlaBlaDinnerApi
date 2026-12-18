using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

namespace BlaBlaDinner.Application.Common.Interfaces.Authentication;

public interface IJwtTokenGenerator
{
    /// <summary>
    /// Generates an access token. When a session id is supplied it becomes the token's <c>jti</c>,
    /// allowing protected endpoints to resolve the session that issued the token.
    /// </summary>
    AccessToken GenerateToken(UserAccount user, SessionId? sessionId = null);
}
