using BlaBlaDinner.Domain.Common.Models;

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

    public static MenuTitle Create(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Menu title is required.", nameof(title));
        }

        var value = title.Trim();

        if (value.Length < MinLength || value.Length > MaxLength)
        {
            throw new ArgumentException(
                $"Menu title must be between {MinLength} and {MaxLength} characters.",
                nameof(title));
        }

        return new MenuTitle(value);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
