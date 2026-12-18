using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Application.Profiles.Common;

/// <summary>
/// Converts the primitive strings on profile commands into domain value objects. Unknown values in
/// controlled vocabularies become validation errors rather than exceptions.
/// </summary>
internal static class ProfileFieldParser
{
    public static ErrorOr<Bio> Bio(string? value) => BlaBlaDinner.Domain.Profiles.ValueObjects.Bio.Create(value);

    public static ErrorOr<HomeBase> HomeBase(HomeBaseCommand? value) =>
        value is null
            ? BlaBlaDinner.Domain.Profiles.ValueObjects.HomeBase.Unknown
            : BlaBlaDinner.Domain.Profiles.ValueObjects.HomeBase.Create(
                value.City,
                value.Region,
                value.CountryCode);

    public static ErrorOr<IReadOnlyList<DietaryTag>> DietaryPreferences(IReadOnlyList<string>? values) =>
        EnumerationValues<DietaryTag>(values, "Dietary preference");

    public static ErrorOr<IReadOnlyList<Allergen>> Allergens(IReadOnlyList<string>? values) =>
        EnumerationValues<Allergen>(values, "Allergen");

    public static ErrorOr<IReadOnlyList<LanguageCode>> Languages(IReadOnlyList<string>? values) =>
        CreatedValues(
            values,
            "Language code",
            BlaBlaDinner.Domain.Profiles.ValueObjects.LanguageCode.Create);

    public static ErrorOr<IReadOnlyList<CuisineTag>> Cuisines(IReadOnlyList<string>? values) =>
        CreatedValues(
            values,
            "Cuisine tag",
            BlaBlaDinner.Domain.Profiles.ValueObjects.CuisineTag.Create);

    private static ErrorOr<IReadOnlyList<T>> EnumerationValues<T>(
        IReadOnlyList<string>? values,
        string field)
        where T : Enumeration
    {
        var result = new List<T>();

        foreach (var value in values ?? [])
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Errors.Profile.Required(field);
            }

            var parsed = Enumeration.FromName<T>(value.Trim().ToUpperInvariant());
            if (parsed.IsError)
            {
                return parsed.Errors;
            }

            result.Add(parsed.Value);
        }

        return result;
    }

    private static ErrorOr<IReadOnlyList<T>> CreatedValues<T>(
        IReadOnlyList<string>? values,
        string field,
        Func<string, ErrorOr<T>> create)
    {
        var result = new List<T>();

        foreach (var value in values ?? [])
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Errors.Profile.Required(field);
            }

            var created = create(value);
            if (created.IsError)
            {
                return created.Errors;
            }

            result.Add(created.Value);
        }

        return result;
    }
}
