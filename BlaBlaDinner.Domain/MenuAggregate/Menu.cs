using BlaBlaDinner.Domain.Common.Models;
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

    private readonly List<MenuReviewId> menuReviewIds = [];

    public string Name { get; }

    public string Description { get; }

    public float AverageRating { get; }

    public IReadOnlyList<MenuSection> Sections => _sections.AsReadOnly();

    public HostId HostId { get; }

    public IReadOnlyList<DinnerId> DinnerIds => _dinnerIds.AsReadOnly();

    public IReadOnlyList<MenuReviewId> MenuReviewIds => menuReviewIds.AsReadOnly();

    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }

    private Menu(MenuId id,
        string name,
        string description,
        HostId hostId,
        DateTime createdDateTime,
        DateTime updatedDateTime,
        List<MenuSection> sections
    ) : base(id)
    {
        Name = name;
        Description = description;
        HostId = hostId;
        _sections =sections;
        CreatedDateTime = createdDateTime;
        UpdatedDateTime = updatedDateTime;
    }

    public static Menu Create(HostId hostId, string name, string description, List<MenuSection>? sections)
    {
        return new Menu(MenuId.CreateUnique(),
            name,
            description,
            hostId,
            DateTime.UtcNow,
            DateTime.UtcNow,
            sections ?? []
        );
    }

}
