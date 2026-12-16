using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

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

    public static ErrorOr<MenuRef> Create(Guid menuId, int menuVersion)
    {
        if (menuId == Guid.Empty)
        {
            return Errors.Dinner.Invalid("Menu id", "Menu id cannot be empty.");
        }

        if (menuVersion < 1)
        {
            return Errors.Dinner.Invalid("Menu version", "Menu version must be at least 1.");
        }

        return new MenuRef(menuId, menuVersion);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return MenuId;
        yield return MenuVersion;
    }
}
