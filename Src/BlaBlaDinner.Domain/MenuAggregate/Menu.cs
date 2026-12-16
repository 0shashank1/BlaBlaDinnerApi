using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
using BlaBlaDinner.Domain.MenuAggregate.Entities;
using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;
using BlaBlaDinner.Domain.MenuReviewAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.MenuAggregate;

public sealed class Menu : AggregateRoot<MenuId>
{
    private readonly List<MenuSection> _sections = [];

    private readonly List<DinnerId> _dinnerIds = [];

    private readonly List<MenuReviewId> _menuReviewIds = [];

    public string Name { get; private set; } = default!;

    public string Description { get; private set; } = default!;

    public AverageRating AverageRating { get; private set; } = default!;

    public IReadOnlyList<MenuSection> Sections => _sections.AsReadOnly();

    public HostId HostId { get; private set; } = default!;

    public IReadOnlyList<DinnerId> DinnerIds => _dinnerIds.AsReadOnly();

    public IReadOnlyList<MenuReviewId> MenuReviewIds => _menuReviewIds.AsReadOnly();

    public DateTime CreatedDateTime { get; private set; }

    public DateTime UpdatedDateTime { get; private set; }

    private Menu()
    {   }

    private Menu(MenuId id,
        string name,
        string description,
        AverageRating averageRating,
        HostId hostId,
        DateTime createdDateTime,
        DateTime updatedDateTime,
        List<MenuSection> sections
    ) : base(id)
    {
        Name = name;
        Description = description;
        AverageRating = averageRating;
        HostId = hostId;
        _sections = sections;
        CreatedDateTime = createdDateTime;
        UpdatedDateTime = updatedDateTime;
    }

    public static Menu Create(
        HostId hostId,
        string name,
        string description,
        List<MenuSection>? sections,
        DateTime createdDateTime)
    {
        return new Menu(
            MenuId.CreateUnique(),
            name,
            description,
            AverageRating.Create(0, 0),
            hostId,
            createdDateTime,
            createdDateTime,
            sections ?? []);
    }


}
