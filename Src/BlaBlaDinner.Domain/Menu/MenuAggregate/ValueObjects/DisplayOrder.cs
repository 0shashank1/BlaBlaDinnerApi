using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

/// <summary>I-MNU-7: contiguous 1..n within the parent.</summary>
public sealed class DisplayOrder : ValueObject
{
    public int Value { get; }

    private DisplayOrder(int value)
    {
        Value = value;
    }

    public static DisplayOrder First => new(1);

    /// <summary>Trusted construction for internally generated contiguous values.</summary>
    public static DisplayOrder From(int value) => new(value);

    public static ErrorOr<DisplayOrder> Create(int value)
    {
        if (value < 1)
        {
            return Errors.Menu.Invalid("Display order", "Display order must be at least 1.");
        }

        return new DisplayOrder(value);
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static DisplayOrder Rehydrate(int value) => new(value);

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}
