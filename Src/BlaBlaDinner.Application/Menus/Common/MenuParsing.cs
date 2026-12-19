using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Application.Menus.Common;

internal static class MenuParsing
{
    public static ErrorOr<CourseType> ParseCourseType(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return CourseType.Other;
        }

        var parsed = Enumeration.FromName<CourseType>(value.Trim().ToUpperInvariant());
        return parsed.IsError
            ? Errors.Menu.Invalid("Course type", $"Unknown course type '{value}'.")
            : parsed.Value;
    }

    public static ErrorOr<SpiceLevel> ParseSpiceLevel(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return SpiceLevel.None;
        }

        var parsed = Enumeration.FromName<SpiceLevel>(value.Trim().ToUpperInvariant());
        return parsed.IsError
            ? Errors.Menu.Invalid("Spice level", $"Unknown spice level '{value}'.")
            : parsed.Value;
    }

    public static ErrorOr<IReadOnlyList<DietaryTag>> ParseDietaryTags(IReadOnlyList<string>? values) =>
        ParseEnumerationList<DietaryTag>(values, "Dietary tag");

    public static ErrorOr<IReadOnlyList<Allergen>> ParseAllergens(IReadOnlyList<string>? values) =>
        ParseEnumerationList<Allergen>(values, "Allergen");

    private static ErrorOr<IReadOnlyList<T>> ParseEnumerationList<T>(IReadOnlyList<string>? values, string field)
        where T : Enumeration
    {
        var result = new List<T>();
        foreach (var value in values ?? [])
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Errors.Menu.Required(field);
            }

            var parsed = Enumeration.FromName<T>(value.Trim().ToUpperInvariant());
            if (parsed.IsError)
            {
                return Errors.Menu.Invalid(field, $"Unknown {field.ToLowerInvariant()} '{value}'.");
            }

            result.Add(parsed.Value);
        }

        return result;
    }
}
