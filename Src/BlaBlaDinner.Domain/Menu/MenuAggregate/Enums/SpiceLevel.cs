using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;

public sealed class SpiceLevel : Enumeration
{
    public static readonly SpiceLevel None = new(1, "NONE");
    public static readonly SpiceLevel Mild = new(2, "MILD");
    public static readonly SpiceLevel Medium = new(3, "MEDIUM");
    public static readonly SpiceLevel Hot = new(4, "HOT");

    private SpiceLevel(int id, string name) : base(id, name)
    {
    }
}
