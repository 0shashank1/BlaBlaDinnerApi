using BlaBlaDinner.Domain.Menu.MenuAggregate.Entities;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Services;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using MenuAggregate = BlaBlaDinner.Domain.Menu.MenuAggregate.Menu;

namespace BlaBlaDinner.Domain.UnitTests.Menu;

public class MenuSnapshotFactoryTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Capture_WhenMenuNotActive_ReturnsSnapshotUnavailable()
    {
        var menu = CreateMenu();

        var result = MenuSnapshotFactory.Capture(menu, Now);

        Assert.True(result.IsError);
        Assert.Equal("Menu.SnapshotUnavailable", result.FirstError.Code);
    }

    [Fact]
    public void Capture_WhenActive_CopiesMenuTreeAsPublishedLanguage()
    {
        var menu = CreateMenu();
        var hostId = menu.HostId.Value;
        var section = menu.AddSection("Mains", CourseType.Main, "Main courses", hostId, Now).Value;
        menu.AddItem(
            section.Id,
            "Pasta",
            "Tomato pasta",
            new[] { DietaryTag.Vegetarian },
            new[] { Allergen.Gluten },
            SpiceLevel.Mild,
            hostId,
            Now);
        menu.Activate(hostId, Now);

        var result = MenuSnapshotFactory.Capture(menu, Now);

        Assert.False(result.IsError);
        var snapshot = result.Value;
        Assert.Equal(menu.Title.Value, snapshot.Title);
        Assert.Equal(menu.Cuisine.Value, snapshot.Cuisine);
        Assert.Equal(menu.Id, snapshot.SourceMenuId);
        Assert.Equal(menu.Version, snapshot.SourceVersion);
        var sectionSnapshot = Assert.Single(snapshot.Sections);
        Assert.Equal("Mains", sectionSnapshot.Name);
        Assert.Equal("MAIN", sectionSnapshot.CourseType);
        var itemSnapshot = Assert.Single(sectionSnapshot.Items);
        Assert.Equal("Pasta", itemSnapshot.Name);
        Assert.Equal("VEGETARIAN", Assert.Single(itemSnapshot.DietaryTags));
        Assert.Equal("GLUTEN", Assert.Single(itemSnapshot.Allergens));
        Assert.Equal("MILD", itemSnapshot.SpiceLevel);
    }

    [Fact]
    public void Capture_DoesNotChangeWhenMenuIsLaterEdited()
    {
        var menu = CreateMenu();
        var hostId = menu.HostId.Value;
        var section = menu.AddSection("Mains", CourseType.Main, null, hostId, Now).Value;
        var item = menu.AddItem(section.Id, "Pasta", "desc", Array.Empty<DietaryTag>(), Array.Empty<Allergen>(), SpiceLevel.Mild, hostId, Now).Value;
        menu.Activate(hostId, Now);
        var snapshot = MenuSnapshotFactory.Capture(menu, Now).Value;

        menu.UpdateItem(section.Id, item.Id, "Changed", "desc", Array.Empty<DietaryTag>(), Array.Empty<Allergen>(), SpiceLevel.Mild, hostId, Now.AddMinutes(1));

        Assert.Equal("Pasta", Assert.Single(Assert.Single(snapshot.Sections).Items).Name);
    }

    private static MenuAggregate CreateMenu() =>
        MenuAggregate.Create(
            HostId.Create(Guid.NewGuid()).Value,
            MenuTitle.Create("Tasting Menu").Value,
            "desc",
            Cuisine.Create("italian").Value,
            Now).Value;
}
