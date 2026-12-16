using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;

public sealed class MenuStatus : Enumeration
{
    public static readonly MenuStatus Draft = new(1, "DRAFT");
    public static readonly MenuStatus Active = new(2, "ACTIVE");
    public static readonly MenuStatus Archived = new(3, "ARCHIVED");

    private MenuStatus(int id, string name) : base(id, name)
    {
    }
}
