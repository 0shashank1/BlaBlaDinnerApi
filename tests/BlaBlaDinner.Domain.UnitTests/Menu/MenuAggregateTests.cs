using ErrorOr;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Entities;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Events;
using MenuAggregate = BlaBlaDinner.Domain.Menu.MenuAggregate.Menu;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Menu;

public class MenuAggregateTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_InitializesDraftMenuWithEvent()
    {
        var hostId = HostId.Create(Guid.NewGuid()).Value;

        var result = MenuAggregate.Create(
            hostId,
            MenuTitle.Create("Tasting Menu").Value,
            "desc",
            Cuisine.Create("italian").Value,
            Now);

        Assert.False(result.IsError);
        var menu = result.Value;
        Assert.Equal(MenuStatus.Draft, menu.Status);
        Assert.Equal(1, menu.Version);
        Assert.Empty(menu.Sections);
        var evt = Assert.IsType<MenuCreated>(Assert.Single(menu.DomainEvents));
        Assert.Equal("Tasting Menu", evt.Title);
        Assert.Null(evt.ClonedFrom);
    }

    [Fact]
    public void AddSection_ByOwner_AddsSectionWithContiguousOrderAndEvent()
    {
        var menu = CreateMenu(out var hostId);

        var result = menu.AddSection("Starters", CourseType.Starter, "Small plates", hostId, Now);

        Assert.False(result.IsError);
        Assert.Equal("Starters", result.Value.Name);
        Assert.Equal(1, result.Value.DisplayOrder.Value);
        Assert.Single(menu.Sections);
        Assert.Contains(menu.DomainEvents, e => e is MenuSectionAdded);
    }

    [Fact]
    public void AddSection_ByNonOwner_ReturnsError()
    {
        var menu = CreateMenu(out _);

        var result = menu.AddSection("Starters", CourseType.Starter, null, Guid.NewGuid(), Now);

        Assert.True(result.IsError);
        Assert.Equal("Menu.NotOwner", result.FirstError.Code);
    }

    [Fact]
    public void AddSection_DuplicateNameCaseInsensitive_ReturnsError()
    {
        var menu = CreateMenuWithSection(out var hostId, out _);

        var result = menu.AddSection("starters", CourseType.Starter, null, hostId, Now);

        Assert.True(result.IsError);
        Assert.Equal("Menu.DuplicateSection", result.FirstError.Code);
    }

    [Fact]
    public void AddSection_OverLimit_ReturnsSectionLimit()
    {
        var menu = CreateMenu(out var hostId);
        for (var i = 0; i < MenuAggregate.MaxSections; i++)
        {
            Assert.False(menu.AddSection($"Section{i}", CourseType.Other, null, hostId, Now).IsError);
        }

        var result = menu.AddSection("Extra", CourseType.Other, null, hostId, Now);

        Assert.True(result.IsError);
        Assert.Equal("Menu.SectionLimit", result.FirstError.Code);
    }

    [Fact]
    public void RenameSection_UpdatesNameAndEvent()
    {
        var menu = CreateMenuWithSection(out var hostId, out var sectionId);

        var result = menu.RenameSection(sectionId, "Appetizers", hostId, Now);

        Assert.False(result.IsError);
        Assert.Equal("Appetizers", menu.Sections[0].Name);
        Assert.Contains(menu.DomainEvents, e => e is MenuSectionRenamed);
    }

    [Fact]
    public void RemoveSection_RenumberSectionsAndEvent()
    {
        var menu = CreateMenu(out var hostId);
        var first = menu.AddSection("A", CourseType.Other, null, hostId, Now).Value;
        menu.AddSection("B", CourseType.Other, null, hostId, Now);
        menu.AddSection("C", CourseType.Other, null, hostId, Now);

        var result = menu.RemoveSection(first.Id, hostId, Now);

        Assert.False(result.IsError);
        Assert.Equal(2, menu.Sections.Count);
        Assert.Equal(1, menu.Sections[0].DisplayOrder.Value);
        Assert.Equal(2, menu.Sections[1].DisplayOrder.Value);
        Assert.Contains(menu.DomainEvents, e => e is MenuSectionRemoved);
    }

    [Fact]
    public void AddItem_AddsWithOrderAndEvent()
    {
        var menu = CreateMenuWithSection(out var hostId, out var sectionId);

        var result = AddItem(menu, sectionId, "Pasta", hostId);

        Assert.False(result.IsError);
        Assert.Equal("Pasta", result.Value.Name);
        Assert.Equal(1, result.Value.DisplayOrder.Value);
        Assert.Single(menu.Sections[0].Items);
        Assert.Contains(menu.DomainEvents, e => e is MenuItemAdded);
    }

    [Fact]
    public void AddItem_DuplicateNameCaseInsensitive_ReturnsError()
    {
        var menu = CreateMenuWithSection(out var hostId, out var sectionId);
        AddItem(menu, sectionId, "Pasta", hostId);

        var result = AddItem(menu, sectionId, "pasta", hostId);

        Assert.True(result.IsError);
        Assert.Equal("Menu.DuplicateItem", result.FirstError.Code);
    }

    [Fact]
    public void AddItem_OverLimit_ReturnsItemLimit()
    {
        var menu = CreateMenuWithSection(out var hostId, out var sectionId);
        for (var i = 0; i < MenuAggregate.MaxItemsPerSection; i++)
        {
            Assert.False(AddItem(menu, sectionId, $"Item{i}", hostId).IsError);
        }

        var result = AddItem(menu, sectionId, "Extra", hostId);

        Assert.True(result.IsError);
        Assert.Equal("Menu.ItemLimit", result.FirstError.Code);
    }

    [Fact]
    public void UpdateItem_UpdatesFieldsAndEvent()
    {
        var menu = CreateMenuWithSection(out var hostId, out var sectionId);
        var item = AddItem(menu, sectionId, "Pasta", hostId).Value;

        var result = menu.UpdateItem(
            sectionId,
            item.Id,
            "New Pasta",
            "New desc",
            new[] { DietaryTag.Vegan },
            new[] { Allergen.Gluten },
            SpiceLevel.Hot,
            hostId,
            Now);

        Assert.False(result.IsError);
        Assert.Equal("New Pasta", item.Name);
        Assert.Equal("New desc", item.Description);
        Assert.Single(item.DietaryTags);
        Assert.Equal(SpiceLevel.Hot, item.SpiceLevel);
        Assert.Contains(menu.DomainEvents, e => e is MenuItemUpdated);
    }

    [Fact]
    public void RemoveItem_RemovesRenumberAndEvent()
    {
        var menu = CreateMenuWithSection(out var hostId, out var sectionId);
        var first = AddItem(menu, sectionId, "A", hostId).Value;
        AddItem(menu, sectionId, "B", hostId);

        var result = menu.RemoveItem(sectionId, first.Id, hostId, Now);

        Assert.False(result.IsError);
        Assert.Single(menu.Sections[0].Items);
        Assert.Equal(1, menu.Sections[0].Items[0].DisplayOrder.Value);
        Assert.Contains(menu.DomainEvents, e => e is MenuItemRemoved);
    }

    [Fact]
    public void Reorder_WithFullIdSets_ReordersAndRenumbers()
    {
        var menu = CreateMenu(out var hostId);
        var a = menu.AddSection("A", CourseType.Other, null, hostId, Now).Value;
        var b = menu.AddSection("B", CourseType.Other, null, hostId, Now).Value;
        var ai = AddItem(menu, a.Id, "A1", hostId).Value;
        var bi = AddItem(menu, b.Id, "B1", hostId).Value;

        var sectionOrder = new[] { b.Id, a.Id };
        var itemOrder = new Dictionary<MenuSectionId, IReadOnlyList<MenuItemId>>
        {
            [a.Id] = new[] { ai.Id },
            [b.Id] = new[] { bi.Id }
        };

        var result = menu.Reorder(sectionOrder, itemOrder, hostId, Now);

        Assert.False(result.IsError);
        Assert.Equal(b.Id, menu.Sections[0].Id);
        Assert.Equal(1, menu.Sections[0].DisplayOrder.Value);
        Assert.Equal(2, menu.Sections[1].DisplayOrder.Value);
        Assert.Contains(menu.DomainEvents, e => e is MenuReordered);
    }

    [Fact]
    public void Reorder_WithIncompleteSectionOrder_ReturnsError()
    {
        var menu = CreateMenu(out var hostId);
        var a = menu.AddSection("A", CourseType.Other, null, hostId, Now).Value;
        menu.AddSection("B", CourseType.Other, null, hostId, Now);
        AddItem(menu, a.Id, "A1", hostId);

        var result = menu.Reorder(
            new[] { a.Id },
            new Dictionary<MenuSectionId, IReadOnlyList<MenuItemId>>(),
            hostId,
            Now);

        Assert.True(result.IsError);
        Assert.Equal("Menu.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void Activate_WithEmptyMenu_ReturnsError()
    {
        var menu = CreateMenu(out var hostId);

        var result = menu.Activate(hostId, Now);

        Assert.True(result.IsError);
        Assert.Equal("Menu.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void Activate_WithFullyPopulatedMenu_SetsActiveAndEvent()
    {
        var menu = CreateMenuWithSection(out var hostId, out var sectionId);
        AddItem(menu, sectionId, "Item", hostId);

        var result = menu.Activate(hostId, Now);

        Assert.False(result.IsError);
        Assert.Equal(MenuStatus.Active, menu.Status);
        Assert.Contains(menu.DomainEvents, e => e is MenuActivated);
    }

    [Fact]
    public void Activate_AlreadyActive_IsIdempotent()
    {
        var menu = CreateMenuWithSection(out var hostId, out var sectionId);
        AddItem(menu, sectionId, "Item", hostId);
        menu.Activate(hostId, Now);
        var version = menu.Version;

        var result = menu.Activate(hostId, Now.AddMinutes(1));

        Assert.False(result.IsError);
        Assert.Equal(version, menu.Version);
    }

    [Fact]
    public void Archive_ThenMutate_ReturnsArchivedError()
    {
        var menu = CreateMenuWithSection(out var hostId, out var sectionId);
        AddItem(menu, sectionId, "Item", hostId);

        var archive = menu.Archive(hostId, Now);
        var add = menu.AddSection("New", CourseType.Other, null, hostId, Now);

        Assert.False(archive.IsError);
        Assert.Equal(MenuStatus.Archived, menu.Status);
        Assert.True(add.IsError);
        Assert.Equal("Menu.Archived", add.FirstError.Code);
    }

    [Fact]
    public void Clone_CreatesNewDraftWithClonedTreeAndFreshIds()
    {
        var menu = CreateMenuWithSection(out var hostId, out var sectionId);
        AddItem(menu, sectionId, "Item", hostId);

        var result = menu.Clone(hostId, Now);

        Assert.False(result.IsError);
        var clone = result.Value;
        Assert.NotEqual(menu.Id, clone.Id);
        Assert.Equal(MenuStatus.Draft, clone.Status);
        Assert.Equal(menu.Id, clone.ClonedFrom);
        Assert.Single(clone.Sections);
        Assert.NotEqual(menu.Sections[0].Id, clone.Sections[0].Id);
        Assert.NotEqual(menu.Sections[0].Items[0].Id, clone.Sections[0].Items[0].Id);
        var evt = Assert.IsType<MenuCreated>(clone.DomainEvents.Single());
        Assert.Equal(menu.Id.Value, evt.ClonedFrom);
    }

    private static MenuAggregate CreateMenu(out Guid hostId)
    {
        hostId = Guid.NewGuid();
        return MenuAggregate.Create(
            HostId.Create(hostId).Value,
            MenuTitle.Create("Tasting Menu").Value,
            "desc",
            Cuisine.Create("italian").Value,
            Now).Value;
    }

    private static MenuAggregate CreateMenuWithSection(out Guid hostId, out MenuSectionId sectionId)
    {
        var menu = CreateMenu(out hostId);
        sectionId = menu.AddSection("Starters", CourseType.Starter, null, hostId, Now).Value.Id;
        return menu;
    }

    private static ErrorOr<MenuItem> AddItem(MenuAggregate menu, MenuSectionId sectionId, string name, Guid hostId) =>
        menu.AddItem(
            sectionId,
            name,
            "desc",
            new[] { DietaryTag.Vegetarian },
            new[] { Allergen.Nuts },
            SpiceLevel.Mild,
            hostId,
            Now);
}
