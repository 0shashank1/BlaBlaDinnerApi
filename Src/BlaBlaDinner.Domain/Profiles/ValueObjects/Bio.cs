using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Profiles.ValueObjects;

/// <summary>Optional self-description, at most 1000 characters.</summary>
public sealed class Bio : ValueObject
{
    public const int MaxLength = 1000;

    public string Value { get; }

    private Bio(string value)
    {
        Value = value;
    }

    public static Bio Empty => new(string.Empty);

    public static ErrorOr<Bio> Create(string? bio)
    {
        var value = (bio ?? string.Empty).Trim();

        if (value.Length > MaxLength)
        {
            return Errors.Profile.Invalid("Bio", $"Bio cannot exceed {MaxLength} characters.");
        }

        return new Bio(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static Bio Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
