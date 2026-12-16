using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.Services;

/// <summary>
/// Domain service that captures an immutable <see cref="MenuSnapshot"/> from a live menu.
/// The Dinner context obtains the snapshot through the Menu ACL and stores it with the dinner,
/// so later menu edits never change a published dinner (I-MNU-8).
/// </summary>
public static class MenuSnapshotFactory
{
    /// <summary>
    /// Creates a snapshot from the menu's current state. Only an ACTIVE menu may be captured —
    /// the Dinner context requires a stable, host-owned catalogue at publish time.
    /// </summary>
    public static MenuSnapshot Capture(Menu menu, DateTime utcNow)
    {
        if (menu.Status != MenuStatus.Active)
        {
            throw new InvalidOperationException(
                "MENU_NOT_ACTIVE: only an ACTIVE menu can be snapshotted for a dinner.");
        }

        return new MenuSnapshot(
            menu.Title.Value,
            menu.Cuisine.Value,
            menu.Id,
            menu.Version,
            utcNow,
            menu.Sections.Select(CaptureSection));
    }

    private static MenuSectionSnapshot CaptureSection(Entities.MenuSection section) =>
        new(
            section.Name,
            section.CourseType.Name,
            section.Description,
            section.DisplayOrder.Value,
            section.Items.Select(CaptureItem).ToList().AsReadOnly());

    private static MenuItemSnapshot CaptureItem(Entities.MenuItem item) =>
        new(
            item.Name,
            item.Description,
            item.DisplayOrder.Value,
            item.DietaryTags.Select(tag => tag.Name).ToList().AsReadOnly(),
            item.Allergens.Select(allergen => allergen.Name).ToList().AsReadOnly(),
            item.SpiceLevel.Name);
}
