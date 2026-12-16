using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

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

    public static ErrorOr<CuisineTag> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Errors.Profile.Required("Cuisine tag");
        }

        return new CuisineTag(value.Trim().ToUpperInvariant());
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static CuisineTag Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
