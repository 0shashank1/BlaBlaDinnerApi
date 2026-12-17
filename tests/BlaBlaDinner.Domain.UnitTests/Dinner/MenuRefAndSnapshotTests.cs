using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Dinner;

public class MenuRefAndSnapshotTests
{
    [Fact]
    public void MenuRef_Create_WithValidValues_ReturnsRef()
    {
        var menuId = Guid.NewGuid();

        var result = MenuRef.Create(menuId, 3);

        Assert.False(result.IsError);
        Assert.Equal(menuId, result.Value.MenuId);
        Assert.Equal(3, result.Value.MenuVersion);
    }

    [Fact]
    public void MenuRef_Create_WithEmptyId_ReturnsError()
    {
        var result = MenuRef.Create(Guid.Empty, 1);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void MenuSnapshot_Create_WithValidValues_ReturnsSnapshot()
    {
        var menuId = Guid.NewGuid();
        var capturedAt = DateTime.UtcNow;

        var result = MenuSnapshot.Create(
            "Sunday Brunch",
            "Italian",
            menuId,
            2,
            capturedAt,
            new[]
            {
                new MenuSectionSnapshot("Starters", "APPETIZER", null, 1,
                    new[] { new MenuItemSnapshot("Bruschetta", "Tomato", 1, Array.Empty<string>(), Array.Empty<string>(), "MILD") })
            });

        Assert.False(result.IsError);
        Assert.Equal("Sunday Brunch", result.Value.Title);
        Assert.Equal("Italian", result.Value.Cuisine);
        Assert.Equal(menuId, result.Value.SourceMenuId);
        Assert.Equal(2, result.Value.SourceVersion);
        Assert.Single(result.Value.Sections);
    }

    [Fact]
    public void MenuSnapshot_Create_WithMissingTitle_ReturnsError()
    {
        var result = MenuSnapshot.Create(" ", "Italian", Guid.NewGuid(), 1, DateTime.UtcNow, Array.Empty<MenuSectionSnapshot>());

        Assert.True(result.IsError);
        Assert.Equal("Dinner.Required", result.FirstError.Code);
    }
}
