using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Menu.Events;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Entities;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.Events;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using ErrorOr;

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
    public static ErrorOr<Menu> Create(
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
    public ErrorOr<Menu> Clone(Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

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
    public ErrorOr<MenuSection> AddSection(
        string name,
        CourseType courseType,
        string? description,
        Guid actorId,
        DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var mutable = EnsureMutable();
        if (mutable.IsError)
        {
            return mutable.Errors;
        }

        if (_sections.Count >= MaxSections)
        {
            return Errors.Menu.SectionLimit;
        }

        var sectionName = RequireName(name, nameof(name));
        if (sectionName.IsError)
        {
            return sectionName.Errors;
        }

        var unique = EnsureSectionNameAvailable(sectionName.Value);
        if (unique.IsError)
        {
            return unique.Errors;
        }

        var section = MenuSection.Create(
            sectionName.Value, courseType, description, DisplayOrder.From(_sections.Count + 1));

        _sections.Add(section);
        BumpVersion(utcNow);
        Raise(new MenuSectionAdded(Id.Value, section.Id.Value, sectionName.Value, utcNow));
        return section;
    }

    public ErrorOr<Success> RenameSection(MenuSectionId sectionId, string name, Guid actorId, DateTime utcNow) =>
        UpdateSection(sectionId, name, null, actorId, utcNow, updateDescription: false);

    public ErrorOr<Success> UpdateSection(
        MenuSectionId sectionId,
        string name,
        string? description,
        Guid actorId,
        DateTime utcNow,
        bool updateDescription = true)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var mutable = EnsureMutable();
        if (mutable.IsError)
        {
            return mutable.Errors;
        }

        var section = FindSection(sectionId);
        if (section.IsError)
        {
            return section.Errors;
        }

        var sectionName = RequireName(name, nameof(name));
        if (sectionName.IsError)
        {
            return sectionName.Errors;
        }

        var unique = EnsureSectionNameAvailable(sectionName.Value, sectionId);
        if (unique.IsError)
        {
            return unique.Errors;
        }

        section.Value.Rename(sectionName.Value);
        if (updateDescription)
        {
            section.Value.SetDescription(description);
        }

        BumpVersion(utcNow);
        Raise(new MenuSectionRenamed(Id.Value, section.Value.Id.Value, sectionName.Value, utcNow));
        return Result.Success;
    }

    public ErrorOr<Success> RemoveSection(MenuSectionId sectionId, Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var mutable = EnsureMutable();
        if (mutable.IsError)
        {
            return mutable.Errors;
        }

        var section = FindSection(sectionId);
        if (section.IsError)
        {
            return section.Errors;
        }

        _sections.Remove(section.Value);
        RenumberSections();

        BumpVersion(utcNow);
        Raise(new MenuSectionRemoved(Id.Value, section.Value.Id.Value, utcNow));
        return Result.Success;
    }

    /// <summary>I-MNU-3/4/7: ≤20 uniquely named items per section.</summary>
    public ErrorOr<MenuItem> AddItem(
        MenuSectionId sectionId,
        string name,
        string description,
        IEnumerable<DietaryTag> dietaryTags,
        IEnumerable<Allergen> allergens,
        SpiceLevel spiceLevel,
        Guid actorId,
        DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var mutable = EnsureMutable();
        if (mutable.IsError)
        {
            return mutable.Errors;
        }

        var section = FindSection(sectionId);
        if (section.IsError)
        {
            return section.Errors;
        }

        if (section.Value.Items.Count >= MaxItemsPerSection)
        {
            return Errors.Menu.ItemLimit;
        }

        var itemName = RequireName(name, nameof(name));
        if (itemName.IsError)
        {
            return itemName.Errors;
        }

        var unique = EnsureItemNameAvailable(section.Value, itemName.Value);
        if (unique.IsError)
        {
            return unique.Errors;
        }

        var item = MenuItem.Create(
            itemName.Value,
            description ?? string.Empty,
            DisplayOrder.From(section.Value.Items.Count + 1),
            dietaryTags,
            allergens,
            spiceLevel);

        section.Value.AddItem(item);
        BumpVersion(utcNow);
        Raise(new MenuItemAdded(Id.Value, section.Value.Id.Value, item.Id.Value, itemName.Value, utcNow));
        return item;
    }

    public ErrorOr<Success> UpdateItem(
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
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var mutable = EnsureMutable();
        if (mutable.IsError)
        {
            return mutable.Errors;
        }

        var section = FindSection(sectionId);
        if (section.IsError)
        {
            return section.Errors;
        }

        var item = FindItem(section.Value, itemId);
        if (item.IsError)
        {
            return item.Errors;
        }

        var itemName = RequireName(name, nameof(name));
        if (itemName.IsError)
        {
            return itemName.Errors;
        }

        var unique = EnsureItemNameAvailable(section.Value, itemName.Value, itemId);
        if (unique.IsError)
        {
            return unique.Errors;
        }

        item.Value.Update(itemName.Value, description ?? string.Empty, dietaryTags, allergens, spiceLevel);
        BumpVersion(utcNow);
        Raise(new MenuItemUpdated(Id.Value, section.Value.Id.Value, item.Value.Id.Value, utcNow));
        return Result.Success;
    }

    public ErrorOr<Success> RemoveItem(MenuSectionId sectionId, MenuItemId itemId, Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var mutable = EnsureMutable();
        if (mutable.IsError)
        {
            return mutable.Errors;
        }

        var section = FindSection(sectionId);
        if (section.IsError)
        {
            return section.Errors;
        }

        var item = FindItem(section.Value, itemId);
        if (item.IsError)
        {
            return item.Errors;
        }

        section.Value.RemoveItem(item.Value.Id);
        RenumberItems(section.Value);

        BumpVersion(utcNow);
        Raise(new MenuItemRemoved(Id.Value, section.Value.Id.Value, item.Value.Id.Value, utcNow));
        return Result.Success;
    }

    /// <summary>I-MNU-7: both levels must be reordered with the full id set exactly once.</summary>
    public ErrorOr<Success> Reorder(
        IReadOnlyList<MenuSectionId> sectionOrder,
        IReadOnlyDictionary<MenuSectionId, IReadOnlyList<MenuItemId>> itemOrder,
        Guid actorId,
        DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var mutable = EnsureMutable();
        if (mutable.IsError)
        {
            return mutable.Errors;
        }

        var sectionIds = _sections.Select(section => section.Id).ToList();
        if (sectionOrder.Count != sectionIds.Count || !sectionOrder.ToHashSet().SetEquals(sectionIds))
        {
            return Errors.Menu.Invalid("Section order", "Section order must contain every section exactly once.");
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
                return Errors.Menu.Invalid("Item order", "Item order is missing a section.");
            }

            var existingIds = section.Items.Select(item => item.Id).ToList();
            if (itemIds.Count != existingIds.Count || !itemIds.ToHashSet().SetEquals(existingIds))
            {
                return Errors.Menu.Invalid(
                    "Item order",
                    "Item order must contain every item of a section exactly once.");
            }

            var orderedItems = itemIds
                .Select(id => section.Items.Single(item => item.Id == id))
                .ToList();

            section.ReplaceItems(orderedItems);
            RenumberItems(section);
        }

        BumpVersion(utcNow);
        Raise(new MenuReordered(Id.Value, utcNow));
        return Result.Success;
    }

    /// <summary>I-MNU-5: at least one section and every section at least one item.</summary>
    public ErrorOr<Success> Activate(Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var mutable = EnsureMutable();
        if (mutable.IsError)
        {
            return mutable.Errors;
        }

        if (Status == MenuStatus.Active)
        {
            return Result.Success;
        }

        if (_sections.Count == 0 || _sections.Any(section => section.Items.Count == 0))
        {
            return Errors.Menu.Invalid(
                "Menu",
                "MENU_NOT_ACTIVATABLE: a menu needs at least one section and every section needs at least one item.");
        }

        Status = MenuStatus.Active;
        BumpVersion(utcNow);
        Raise(new MenuActivated(Id.Value, Version, utcNow));
        return Result.Success;
    }

    /// <summary>I-MNU-6: archived menus are immutable and disappear from pickers.</summary>
    public ErrorOr<Success> Archive(Guid actorId, DateTime utcNow)
    {
        var owner = EnsureOwner(actorId);
        if (owner.IsError)
        {
            return owner.Errors;
        }

        var mutable = EnsureMutable();
        if (mutable.IsError)
        {
            return mutable.Errors;
        }

        Status = MenuStatus.Archived;
        BumpVersion(utcNow);
        Raise(new MenuArchived(Id.Value, utcNow));
        return Result.Success;
    }

    public IReadOnlyList<DomainEvent> PullDomainEvents()
    {
        var events = _domainEvents.ToList();
        _domainEvents.Clear();
        return events;
    }

    private ErrorOr<Success> EnsureOwner(Guid actorId)
    {
        if (actorId != HostId.Value)
        {
            return Errors.Menu.NotOwner;
        }

        return Result.Success;
    }

    private ErrorOr<Success> EnsureMutable()
    {
        if (Status == MenuStatus.Archived)
        {
            return Errors.Menu.Archived;
        }

        return Result.Success;
    }

    private static ErrorOr<string> RequireName(string name, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Errors.Menu.Required(parameterName);
        }

        return name.Trim();
    }

    private ErrorOr<Success> EnsureSectionNameAvailable(string name, MenuSectionId? except = null)
    {
        if (_sections.Any(section =>
            section.Id != except &&
            string.Equals(section.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return Errors.Menu.DuplicateSection;
        }

        return Result.Success;
    }

    private static ErrorOr<Success> EnsureItemNameAvailable(MenuSection section, string name, MenuItemId? except = null)
    {
        if (section.Items.Any(item =>
            item.Id != except &&
            string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return Errors.Menu.DuplicateItem;
        }

        return Result.Success;
    }

    private ErrorOr<MenuSection> FindSection(MenuSectionId sectionId)
    {
        var section = _sections.SingleOrDefault(candidate => candidate.Id == sectionId);
        return section is null ? Errors.Menu.SectionNotFound : section;
    }

    private static ErrorOr<MenuItem> FindItem(MenuSection section, MenuItemId itemId)
    {
        var item = section.Items.SingleOrDefault(candidate => candidate.Id == itemId);
        return item is null ? Errors.Menu.ItemNotFound : item;
    }

    private void RenumberSections()
    {
        for (var index = 0; index < _sections.Count; index++)
        {
            _sections[index].SetDisplayOrder(DisplayOrder.From(index + 1));
        }
    }

    private static void RenumberItems(MenuSection section)
    {
        for (var index = 0; index < section.Items.Count; index++)
        {
            section.Items[index].SetDisplayOrder(DisplayOrder.From(index + 1));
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
