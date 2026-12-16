using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>Identity-only reference to a menu version in the Menu context.</summary>
public sealed class MenuRef : ValueObject
{
    public Guid MenuId { get; }
    public int MenuVersion { get; }

    private MenuRef(Guid menuId, int menuVersion)
    {
        MenuId = menuId;
        MenuVersion = menuVersion;
    }

    public static MenuRef Create(Guid menuId, int menuVersion)
    {
        if (menuId == Guid.Empty)
        {
            throw new ArgumentException("Menu id cannot be empty.", nameof(menuId));
        }

        if (menuVersion < 1)
        {
            throw new ArgumentException("Menu version must be at least 1.", nameof(menuVersion));
        }

        return new MenuRef(menuId, menuVersion);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return MenuId;
        yield return MenuVersion;
    }
}
