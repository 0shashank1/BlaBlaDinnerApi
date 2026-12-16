using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>Dinner context's copy of the controlled dietary vocabulary.</summary>
public sealed class DietaryTag : Enumeration
{
    public static readonly DietaryTag Vegetarian = new(1, "VEGETARIAN");
    public static readonly DietaryTag Vegan = new(2, "VEGAN");
    public static readonly DietaryTag NonVegetarian = new(3, "NON_VEGETARIAN");
    public static readonly DietaryTag Halal = new(4, "HALAL");
    public static readonly DietaryTag Jain = new(5, "JAIN");
    public static readonly DietaryTag GlutenFree = new(6, "GLUTEN_FREE");
    public static readonly DietaryTag DairyFree = new(7, "DAIRY_FREE");
    public static readonly DietaryTag NutFree = new(8, "NUT_FREE");

    private DietaryTag(int id, string name) : base(id, name) { }
}

/// <summary>Dinner context's copy of the controlled cuisine vocabulary.</summary>
public sealed class CuisineTag : ValueObject
{
    public string Value { get; }
    private CuisineTag(string value) => Value = value;

    public static ErrorOr<CuisineTag> Create(string cuisine)
    {
        if (string.IsNullOrWhiteSpace(cuisine))
        {
            return Errors.Dinner.Required("Cuisine tag");
        }

        return new CuisineTag(cuisine.Trim().ToUpperInvariant());
    }

    /// <summary>Trusted construction for repository materialisation.</summary>
    public static CuisineTag Rehydrate(string value) => new(value);

    public override IEnumerable<object> GetEqualityComponents() { yield return Value; }
    public override string ToString() => Value;
}
