using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>Public dinner title. The model does not fix a length; non-empty and trimmed.</summary>
public sealed class DinnerTitle : ValueObject
{
    public string Value { get; }
    private DinnerTitle(string value) => Value = value;

    public static DinnerTitle Create(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Dinner title is required.", nameof(title));
        }

        return new DinnerTitle(title.Trim());
    }

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}

/// <summary>Optional public description.</summary>
public sealed class DinnerDescription : ValueObject
{
    public const int MaxLength = 2000;

    public string Value { get; }
    private DinnerDescription(string value) => Value = value;

    public static DinnerDescription Create(string? description)
    {
        var value = (description ?? string.Empty).Trim();
        if (value.Length > MaxLength)
        {
            throw new ArgumentException($"Description cannot exceed {MaxLength} characters.", nameof(description));
        }

        return new DinnerDescription(value);
    }

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
