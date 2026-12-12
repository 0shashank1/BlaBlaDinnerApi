using BlaBlaDinner.Domain.User;

namespace BlaBlaDinner.Application.Authentication.Common;

public record AuthenticationResult
(
    User User,
    string Token
);
