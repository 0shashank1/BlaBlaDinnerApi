using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>Public dinner title. The model does not fix a length; non-empty and trimmed.</summary>
public sealed class DinnerTitle : ValueObject
{
    public string Value { get; }
    private DinnerTitle(string value) => Value = value;

    public static ErrorOr<DinnerTitle> Create(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Errors.Dinner.Required("Dinner title");
        }

        return new DinnerTitle(title.Trim());
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static DinnerTitle Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}

/// <summary>Optional public description.</summary>
public sealed class DinnerDescription : ValueObject
{
    public const int MaxLength = 2000;

    public string Value { get; }
    private DinnerDescription(string value) => Value = value;

    public static ErrorOr<DinnerDescription> Create(string? description)
    {
        var value = (description ?? string.Empty).Trim();
        if (value.Length > MaxLength)
        {
            return Errors.Dinner.Invalid("Description", $"Description cannot exceed {MaxLength} characters.");
        }

        return new DinnerDescription(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static DinnerDescription Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
