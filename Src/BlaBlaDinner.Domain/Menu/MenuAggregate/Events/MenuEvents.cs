using BlaBlaDinner.Domain.Menu.Events;

namespace BlaBlaDinner.Domain.Menu.MenuAggregate.Events;

public sealed record MenuCreated : DomainEvent
{
    public MenuCreated(Guid menuId, Guid hostId, string title, Guid? clonedFrom, DateTime occurredAtUtc)
    {
        AggregateId = menuId;
        HostId = hostId;
        Title = title;
        ClonedFrom = clonedFrom;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid HostId { get; init; }
    public string Title { get; init; }
    public Guid? ClonedFrom { get; init; }
}

public sealed record MenuSectionAdded : DomainEvent
{
    public MenuSectionAdded(Guid menuId, Guid sectionId, string name, DateTime occurredAtUtc)
    {
        AggregateId = menuId;
        SectionId = sectionId;
        Name = name;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid SectionId { get; init; }
    public string Name { get; init; }
}

public sealed record MenuSectionRenamed : DomainEvent
{
    public MenuSectionRenamed(Guid menuId, Guid sectionId, string name, DateTime occurredAtUtc)
    {
        AggregateId = menuId;
        SectionId = sectionId;
        Name = name;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid SectionId { get; init; }
    public string Name { get; init; }
}

public sealed record MenuSectionRemoved : DomainEvent
{
    public MenuSectionRemoved(Guid menuId, Guid sectionId, DateTime occurredAtUtc)
    {
        AggregateId = menuId;
        SectionId = sectionId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid SectionId { get; init; }
}

public sealed record MenuItemAdded : DomainEvent
{
    public MenuItemAdded(Guid menuId, Guid sectionId, Guid itemId, string name, DateTime occurredAtUtc)
    {
        AggregateId = menuId;
        SectionId = sectionId;
        ItemId = itemId;
        Name = name;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid SectionId { get; init; }
    public Guid ItemId { get; init; }
    public string Name { get; init; }
}

public sealed record MenuItemUpdated : DomainEvent
{
    public MenuItemUpdated(Guid menuId, Guid sectionId, Guid itemId, DateTime occurredAtUtc)
    {
        AggregateId = menuId;
        SectionId = sectionId;
        ItemId = itemId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid SectionId { get; init; }
    public Guid ItemId { get; init; }
}

public sealed record MenuItemRemoved : DomainEvent
{
    public MenuItemRemoved(Guid menuId, Guid sectionId, Guid itemId, DateTime occurredAtUtc)
    {
        AggregateId = menuId;
        SectionId = sectionId;
        ItemId = itemId;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid SectionId { get; init; }
    public Guid ItemId { get; init; }
}

public sealed record MenuReordered : DomainEvent
{
    public MenuReordered(Guid menuId, DateTime occurredAtUtc)
    {
        AggregateId = menuId;
        OccurredAtUtc = occurredAtUtc;
    }
}

public sealed record MenuActivated : DomainEvent
{
    public MenuActivated(Guid menuId, int version, DateTime occurredAtUtc)
    {
        AggregateId = menuId;
        Version = version;
        OccurredAtUtc = occurredAtUtc;
    }

    public int Version { get; init; }
}

public sealed record MenuArchived : DomainEvent
{
    public MenuArchived(Guid menuId, DateTime occurredAtUtc)
    {
        AggregateId = menuId;
        OccurredAtUtc = occurredAtUtc;
    }
}
