using ErrorOr;

namespace BlaBlaDinner.Domain.Common.Errors;

public static partial class Errors
{
    /// <summary>Shared-kernel validation failures used by more than one bounded context.</summary>
    public static class Common
    {
        public static Error Required(string code, string description) =>
            Error.Validation(code, description);

        public static Error Invalid(string code, string description) =>
            Error.Validation(code, description);

        public static Error Conflict(string code, string description) =>
            Error.Conflict(code, description);

        public static Error NotFound(string code, string description) =>
            Error.NotFound(code, description);

        public static Error Forbidden(string code, string description) =>
            Error.Forbidden(code, description);
    }
}
