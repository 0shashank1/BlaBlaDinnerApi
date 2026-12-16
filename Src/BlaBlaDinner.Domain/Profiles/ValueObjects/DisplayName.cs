using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Profiles.ValueObjects;

/// <summary>Public display name, 2..50 characters (the only identity field shown publicly).</summary>
public sealed class DisplayName : ValueObject
{
    public const int MinLength = 2;
    public const int MaxLength = 50;

    public string Value { get; }

    private DisplayName(string value)
    {
        Value = value;
    }

    public static DisplayName Create(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new ArgumentException("Display name is required.", nameof(displayName));
        }

        var value = displayName.Trim();

        if (value.Length < MinLength || value.Length > MaxLength)
        {
            throw new ArgumentException(
                $"Display name must be between {MinLength} and {MaxLength} characters.",
                nameof(displayName));
        }

        return new DisplayName(value);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
