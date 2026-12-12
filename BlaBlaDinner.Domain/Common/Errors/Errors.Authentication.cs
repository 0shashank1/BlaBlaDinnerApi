using ErrorOr;

namespace BlaBlaDinner.Domain.Common.Errors;

public static partial class Errors
{

    public static class Authentication
    {
        public static Error InvalidCredentials => Error.Validation(
            code: "Auth.InvalidCreadentials",
            description: "Invalid credentials");
    }
}
