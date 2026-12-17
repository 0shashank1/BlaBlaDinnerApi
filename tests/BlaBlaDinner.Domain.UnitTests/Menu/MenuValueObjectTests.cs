using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Menu;

public class MenuValueObjectTests
{
    [Fact]
    public void MenuTitle_Create_TrimsAndValidatesLength()
    {
        var ok = MenuTitle.Create("  Tasting Menu  ");

        Assert.False(ok.IsError);
        Assert.Equal("Tasting Menu", ok.Value.Value);

        var tooShort = MenuTitle.Create("ab");
        Assert.True(tooShort.IsError);
        Assert.Equal("Menu.Invalid", tooShort.FirstError.Code);
    }

    [Fact]
    public void Cuisine_Create_TrimsAndUppercases()
    {
        var result = Cuisine.Create("  south indian ");

        Assert.False(result.IsError);
        Assert.Equal("SOUTH INDIAN", result.Value.Value);
    }

    [Fact]
    public void DisplayOrder_Create_RejectsLessThanOne()
    {
        Assert.False(DisplayOrder.Create(1).IsError);
        var result = DisplayOrder.Create(0);

        Assert.True(result.IsError);
        Assert.Equal("Menu.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void Ids_Create_RejectEmptyAndCreateUniqueGenerates()
    {
        Assert.True(HostId.Create(Guid.Empty).IsError);
        Assert.True(MenuId.Create(Guid.Empty).IsError);
        Assert.True(MenuSectionId.Create(Guid.Empty).IsError);
        Assert.True(MenuItemId.Create(Guid.Empty).IsError);

        Assert.NotEqual(Guid.Empty, MenuId.CreateUnique().Value);
        Assert.NotEqual(Guid.Empty, MenuSectionId.CreateUnique().Value);
        Assert.NotEqual(Guid.Empty, MenuItemId.CreateUnique().Value);
    }
}
