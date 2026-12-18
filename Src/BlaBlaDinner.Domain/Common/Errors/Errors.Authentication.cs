using ErrorOr;

namespace BlaBlaDinner.Domain.Common.Errors;

public static partial class Errors
{
    public static class Authentication
    {
        public static Error InvalidCredentials => Error.Validation(
            code: "Auth.InvalidCredentials",
            description: "Invalid credentials.");

        public static Error InvalidAccessToken => Error.Unauthorized(
            code: "Auth.InvalidAccessToken",
            description: "The access token does not identify a user.");

        public static Error InvalidRefreshToken => Error.Unauthorized(
            code: "Auth.InvalidRefreshToken",
            description: "The refresh token is invalid or expired.");
    }
}
