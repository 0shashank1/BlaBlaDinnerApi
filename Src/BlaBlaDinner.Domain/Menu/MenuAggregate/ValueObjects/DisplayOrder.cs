using BlaBlaDinner.Domain.Common.Models;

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

    public static DisplayOrder Create(int value)
    {
        if (value < 1)
        {
            throw new ArgumentException("Display order must be at least 1.", nameof(value));
        }

        return new DisplayOrder(value);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}
