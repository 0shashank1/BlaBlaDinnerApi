using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.UserAggregate;

public sealed class PasswordHash : ValueObject
{
    public string Value { get; }

    private PasswordHash(string value)
    {
        Value = value;
    }

    public static ErrorOr<PasswordHash> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Errors.User.InvalidPasswordHash;

        return new PasswordHash(value);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}
