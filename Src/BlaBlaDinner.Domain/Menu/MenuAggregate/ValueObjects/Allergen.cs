using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

/// <summary>Menu context's copy of the controlled allergen vocabulary (H11).</summary>
public sealed class Allergen : Enumeration
{
    public static readonly Allergen Gluten = new(1, "GLUTEN");
    public static readonly Allergen Dairy = new(2, "DAIRY");
    public static readonly Allergen Nuts = new(3, "NUTS");
    public static readonly Allergen Peanuts = new(4, "PEANUTS");
    public static readonly Allergen Eggs = new(5, "EGGS");
    public static readonly Allergen Soy = new(6, "SOY");
    public static readonly Allergen Fish = new(7, "FISH");
    public static readonly Allergen Shellfish = new(8, "SHELLFISH");
    public static readonly Allergen Sesame = new(9, "SESAME");
    public static readonly Allergen Mustard = new(10, "MUSTARD");

    private Allergen(int id, string name) : base(id, name)
    {
    }
}
