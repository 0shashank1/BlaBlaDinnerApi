using BlaBlaDinner.Domain.Common.Models;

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

    public static Bio Create(string? bio)
    {
        var value = (bio ?? string.Empty).Trim();

        if (value.Length > MaxLength)
        {
            throw new ArgumentException($"Bio cannot exceed {MaxLength} characters.", nameof(bio));
        }

        return new Bio(value);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
