using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
using BlaBlaDinner.Domain.MenuAggregate;
using BlaBlaDinner.Domain.MenuAggregate.Entities;

namespace BlaBlaDinner.Domain.UnitTests;

public class MenuTests
{
    [Fact]
    public void Create_ShouldSetExpectedProperties()
    {
        var hostId = HostId.CreateUnique();
        var created = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var sections = new List<MenuSection>
        {
            MenuSection.Create("Starters", "Fresh starters", new List<MenuItem>
            {
                MenuItem.Create("Soup", "Tomato soup")
            })
        };

        var menu = Menu.Create(hostId, "Dinner Menu", "Tasty", sections, created);

        Assert.Equal("Dinner Menu", menu.Name);
        Assert.Equal("Tasty", menu.Description);
        Assert.Equal(hostId, menu.HostId);
        Assert.Equal(created, menu.CreatedDateTime);
        Assert.Equal(created, menu.UpdatedDateTime);
        Assert.Single(menu.Sections);
        Assert.Single(menu.Sections[0].MenuItems);
    }
}
