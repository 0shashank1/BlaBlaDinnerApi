using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Profiles.ValueObjects;

/// <summary>
/// Cuisine from the controlled vocabulary (e.g. HYDERABADI, SOUTH_INDIAN). Kept as a value object
/// so new cuisines do not require a code change; validation against the vocabulary is an
/// application-level concern.
/// </summary>
public sealed class CuisineTag : ValueObject
{
    public string Value { get; }

    private CuisineTag(string value)
    {
        Value = value;
    }

    public static CuisineTag Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Cuisine tag is required.", nameof(value));
        }

        return new CuisineTag(value.Trim().ToUpperInvariant());
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
