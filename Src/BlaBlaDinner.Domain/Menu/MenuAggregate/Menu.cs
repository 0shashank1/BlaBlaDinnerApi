using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Menu.Events;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Entities;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Events;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate;

/// <summary>
/// Host-owned catalogue with the structure Menu → Section (sub-menu) → Item.
/// Implements I-MNU-1..8 from the redesigned domain model. Published dinners hold an immutable
/// MenuSnapshot, so edits here never change a live dinner.
/// </summary>
public sealed class Menu : AggregateRoot<MenuId>
{
    public const int MaxSections = 10;
    public const int MaxItemsPerSection = 20;

    private readonly List<MenuSection> _sections = [];
    private readonly List<DomainEvent> _domainEvents = [];

    private Menu() { }

    private Menu(
        MenuId id,
        HostId hostId,
        MenuTitle title,
        string description,
        Cuisine cuisine,
        MenuStatus status,
        MenuId? clonedFrom,
        IEnumerable<MenuSection> sections,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) : base(id)
    {
        HostId = hostId;
        Title = title;
        Description = description;
        Cuisine = cuisine;
        Status = status;
        ClonedFrom = clonedFrom;
        _sections.AddRange(sections);
        Version = version;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
    }

    public HostId HostId { get; private set; } = default!;
    public MenuTitle Title { get; private set; } = default!;
    public string Description { get; private set; } = default!;
    public Cuisine Cuisine { get; private set; } = default!;
    public MenuStatus Status { get; private set; } = default!;
    public MenuId? ClonedFrom { get; private set; }
    public int Version { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public IReadOnlyList<MenuSection> Sections => _sections.AsReadOnly();
    public IReadOnlyList<DomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>I-MNU-1/2: a new menu starts DRAFT and belongs to the acting host.</summary>
    public static Menu Create(
        HostId hostId,
        MenuTitle title,
        string description,
        Cuisine cuisine,
        DateTime utcNow)
    {
        var menu = new Menu(
            MenuId.CreateUnique(), hostId, title, description ?? string.Empty, cuisine,
            MenuStatus.Draft, null, [], version: 1, utcNow, utcNow);

        menu.Raise(new MenuCreated(menu.Id.Value, hostId.Value, title.Value, null, utcNow));
        return menu;
    }

    /// <summary>Reconstitutes state for a repository. Raises no events.</summary>
    public static Menu Rehydrate(
        MenuId id,
        HostId hostId,
        MenuTitle title,
        string description,
        Cuisine cuisine,
        MenuStatus status,
        MenuId? clonedFrom,
        IEnumerable<MenuSection> sections,
        int version,
        DateTime createdAtUtc,
        DateTime updatedAtUtc) =>
        new(id, hostId, title, description, cuisine, status, clonedFrom, sections, version,
            createdAtUtc, updatedAtUtc);

    /// <summary>US-MNU-06: copies the tree with fresh child ids; the clone starts DRAFT.</summary>
    public Menu Clone(Guid actorId, DateTime utcNow)
    {
        EnsureOwner(actorId);

        var clone = new Menu(
            MenuId.CreateUnique(),
            HostId,
            Title,
            Description,
            Cuisine,
            MenuStatus.Draft,
            Id,
            Sections.Select(section => section.Clone()),
            version: 1,
            utcNow,
            utcNow);

        clone.Raise(new MenuCreated(clone.Id.Value, HostId.Value, Title.Value, Id.Value, utcNow));
        return clone;
    }

    /// <summary>I-MNU-3/4/7: ≤10 uniquely named sections, contiguous display order.</summary>
    public MenuSection AddSection(
        string name,
        CourseType courseType,
        string? description,
        Guid actorId,
        DateTime utcNow)
    {
        EnsureOwner(actorId);
        EnsureMutable();

        if (_sections.Count >= MaxSections)
        {
            throw new InvalidOperationException($"MENU_SECTION_LIMIT: a menu can have at most {MaxSections} sections.");
        }

        var sectionName = RequireName(name, nameof(name));
        EnsureSectionNameAvailable(sectionName);

        var section = MenuSection.Create(
            sectionName, courseType, description, DisplayOrder.Create(_sections.Count + 1));

        _sections.Add(section);
        BumpVersion(utcNow);
        Raise(new MenuSectionAdded(Id.Value, section.Id.Value, sectionName, utcNow));
        return section;
    }

    public void RenameSection(MenuSectionId sectionId, string name, Guid actorId, DateTime utcNow)
    {
        EnsureOwner(actorId);
        EnsureMutable();

        var section = FindSection(sectionId);
        var sectionName = RequireName(name, nameof(name));
        EnsureSectionNameAvailable(sectionName, sectionId);

        section.Rename(sectionName);
        BumpVersion(utcNow);
        Raise(new MenuSectionRenamed(Id.Value, section.Id.Value, sectionName, utcNow));
    }

    public void RemoveSection(MenuSectionId sectionId, Guid actorId, DateTime utcNow)
    {
        EnsureOwner(actorId);
        EnsureMutable();

        var section = FindSection(sectionId);
        _sections.Remove(section);
        RenumberSections();

        BumpVersion(utcNow);
        Raise(new MenuSectionRemoved(Id.Value, section.Id.Value, utcNow));
    }

    /// <summary>I-MNU-3/4/7: ≤20 uniquely named items per section.</summary>
    public MenuItem AddItem(
        MenuSectionId sectionId,
        string name,
        string description,
        IEnumerable<DietaryTag> dietaryTags,
        IEnumerable<Allergen> allergens,
        SpiceLevel spiceLevel,
        Guid actorId,
        DateTime utcNow)
    {
        EnsureOwner(actorId);
        EnsureMutable();

        var section = FindSection(sectionId);
        if (section.Items.Count >= MaxItemsPerSection)
        {
            throw new InvalidOperationException($"MENU_ITEM_LIMIT: a section can have at most {MaxItemsPerSection} items.");
        }

        var itemName = RequireName(name, nameof(name));
        EnsureItemNameAvailable(section, itemName);

        var item = MenuItem.Create(
            itemName,
            description ?? string.Empty,
            DisplayOrder.Create(section.Items.Count + 1),
            dietaryTags,
            allergens,
            spiceLevel);

        section.AddItem(item);
        BumpVersion(utcNow);
        Raise(new MenuItemAdded(Id.Value, section.Id.Value, item.Id.Value, itemName, utcNow));
        return item;
    }

    public void UpdateItem(
        MenuSectionId sectionId,
        MenuItemId itemId,
        string name,
        string description,
        IEnumerable<DietaryTag> dietaryTags,
        IEnumerable<Allergen> allergens,
        SpiceLevel spiceLevel,
        Guid actorId,
        DateTime utcNow)
    {
        EnsureOwner(actorId);
        EnsureMutable();

        var section = FindSection(sectionId);
        var item = FindItem(section, itemId);
        var itemName = RequireName(name, nameof(name));
        EnsureItemNameAvailable(section, itemName, itemId);

        item.Update(itemName, description ?? string.Empty, dietaryTags, allergens, spiceLevel);
        BumpVersion(utcNow);
        Raise(new MenuItemUpdated(Id.Value, section.Id.Value, item.Id.Value, utcNow));
    }

    public void RemoveItem(MenuSectionId sectionId, MenuItemId itemId, Guid actorId, DateTime utcNow)
    {
        EnsureOwner(actorId);
        EnsureMutable();

        var section = FindSection(sectionId);
        var item = FindItem(section, itemId);
        section.RemoveItem(item.Id);
        RenumberItems(section);

        BumpVersion(utcNow);
        Raise(new MenuItemRemoved(Id.Value, section.Id.Value, item.Id.Value, utcNow));
    }

    /// <summary>I-MNU-7: both levels must be reordered with the full id set exactly once.</summary>
    public void Reorder(
        IReadOnlyList<MenuSectionId> sectionOrder,
        IReadOnlyDictionary<MenuSectionId, IReadOnlyList<MenuItemId>> itemOrder,
        Guid actorId,
        DateTime utcNow)
    {
        EnsureOwner(actorId);
        EnsureMutable();

        var sectionIds = _sections.Select(section => section.Id).ToList();
        if (sectionOrder.Count != sectionIds.Count || !sectionOrder.ToHashSet().SetEquals(sectionIds))
        {
            throw new ArgumentException("Section order must contain every section exactly once.", nameof(sectionOrder));
        }

        var orderedSections = sectionOrder
            .Select(id => _sections.Single(section => section.Id == id))
            .ToList();

        _sections.Clear();
        _sections.AddRange(orderedSections);
        RenumberSections();

        foreach (var section in _sections)
        {
            if (!itemOrder.TryGetValue(section.Id, out var itemIds))
            {
                throw new ArgumentException("Item order is missing a section.", nameof(itemOrder));
            }

            var existingIds = section.Items.Select(item => item.Id).ToList();
            if (itemIds.Count != existingIds.Count || !itemIds.ToHashSet().SetEquals(existingIds))
            {
                throw new ArgumentException("Item order must contain every item of a section exactly once.", nameof(itemOrder));
            }

            var orderedItems = itemIds
                .Select(id => section.Items.Single(item => item.Id == id))
                .ToList();

            section.ReplaceItems(orderedItems);
            RenumberItems(section);
        }

        BumpVersion(utcNow);
        Raise(new MenuReordered(Id.Value, utcNow));
    }

    /// <summary>I-MNU-5: at least one section and every section at least one item.</summary>
    public void Activate(Guid actorId, DateTime utcNow)
    {
        EnsureOwner(actorId);
        EnsureMutable();

        if (Status == MenuStatus.Active)
        {
            return;
        }

        if (_sections.Count == 0 || _sections.Any(section => section.Items.Count == 0))
        {
            throw new InvalidOperationException(
                "MENU_NOT_ACTIVATABLE: a menu needs at least one section and every section needs at least one item.");
        }

        Status = MenuStatus.Active;
        BumpVersion(utcNow);
        Raise(new MenuActivated(Id.Value, Version, utcNow));
    }

    /// <summary>I-MNU-6: archived menus are immutable and disappear from pickers.</summary>
    public void Archive(Guid actorId, DateTime utcNow)
    {
        EnsureOwner(actorId);
        EnsureMutable();

        Status = MenuStatus.Archived;
        BumpVersion(utcNow);
        Raise(new MenuArchived(Id.Value, utcNow));
    }

    public IReadOnlyList<DomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToList();
        _domainEvents.Clear();
        return events;
    }

    private void EnsureOwner(Guid actorId)
    {
        if (actorId != HostId.Value)
        {
            throw new InvalidOperationException("Only the owning host may modify this menu.");
        }
    }

    private void EnsureMutable()
    {
        if (Status == MenuStatus.Archived)
        {
            throw new InvalidOperationException("MENU_ARCHIVED: archived menus cannot be changed.");
        }
    }

    private static string RequireName(string name, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required.", parameterName);
        }

        return name.Trim();
    }

    private void EnsureSectionNameAvailable(string name, MenuSectionId? except = null)
    {
        if (_sections.Any(section =>
            section.Id != except &&
            string.Equals(section.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("MENU_DUPLICATE_SECTION: section names must be unique within a menu.");
        }
    }

    private static void EnsureItemNameAvailable(MenuSection section, string name, MenuItemId? except = null)
    {
        if (section.Items.Any(item =>
            item.Id != except &&
            string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("MENU_DUPLICATE_ITEM: item names must be unique within a section.");
        }
    }

    private MenuSection FindSection(MenuSectionId sectionId) =>
        _sections.SingleOrDefault(section => section.Id == sectionId)
        ?? throw new InvalidOperationException("Section does not belong to this menu.");

    private static MenuItem FindItem(MenuSection section, MenuItemId itemId) =>
        section.Items.SingleOrDefault(item => item.Id == itemId)
        ?? throw new InvalidOperationException("Item does not belong to this section.");

    private void RenumberSections()
    {
        for (var index = 0; index < _sections.Count; index++)
        {
            _sections[index].SetDisplayOrder(DisplayOrder.Create(index + 1));
        }
    }

    private static void RenumberItems(MenuSection section)
    {
        for (var index = 0; index < section.Items.Count; index++)
        {
            section.Items[index].SetDisplayOrder(DisplayOrder.Create(index + 1));
        }
    }

    private void BumpVersion(DateTime utcNow)
    {
        Version++;
        UpdatedAtUtc = utcNow;
    }

    private void Raise(DomainEvent domainEvent)
    {
        domainEvent.AggregateVersion = Version;
        _domainEvents.Add(domainEvent);
    }
}
