using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

/// <summary>I-MNU-2: title is 3..80 characters.</summary>
public sealed class MenuTitle : ValueObject
{
    public const int MinLength = 3;
    public const int MaxLength = 80;

    public string Value { get; }

    private MenuTitle(string value)
    {
        Value = value;
    }

    public static ErrorOr<MenuTitle> Create(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Errors.Menu.Required("Menu title");
        }

        var value = title.Trim();

        if (value.Length < MinLength || value.Length > MaxLength)
        {
            return Errors.Menu.Invalid(
                "Menu title",
                $"Menu title must be between {MinLength} and {MaxLength} characters.");
        }

        return new MenuTitle(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static MenuTitle Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
