using BlaBlaDinner.Domain.UserAggregate;

namespace BlaBlaDinner.Application.Authentication.Common;

public record AuthenticationResult
(
    User User,
    string Token
);
