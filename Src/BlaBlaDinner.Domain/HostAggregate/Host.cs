using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;
using BlaBlaDinner.Domain.UserAggregate;

namespace BlaBlaDinner.Domain.HostAggregate;

public sealed class Host: AggregateRoot<HostId>
{

    private Host() {}

    private Host(HostId id,
        string firstName,
        string lastName,
        Url profileImage,
        AverageRating averageRating,
        UserId userId,
        List<MenuId> menuIds,
        List<DinnerId> dinnerIds,
        DateTime createdDateTime,
        DateTime updatedDateTime

    ) : base(id)
    {
        FirstName = firstName;
        LastName = lastName;
        ProfileImage = profileImage;
        AverageRating = averageRating;
        UserId = userId;
        _menuIds = menuIds;
        _dinnerIds = dinnerIds;
        CreatedDateTime = createdDateTime;
        UpdatedDateTime = updatedDateTime;

    }
    public string FirstName { get; } = default!;

    public string LastName { get; } = default!;

    public Url ProfileImage { get; } = default!;

    public AverageRating AverageRating { get; } = default!;

    public UserId UserId { get; } = default!;

    private readonly List<MenuId> _menuIds = [];

    private readonly List<DinnerId> _dinnerIds = [];

    public IReadOnlyList<MenuId> MenuIds => _menuIds.AsReadOnly();

    public IReadOnlyList<DinnerId> DinnerIds => _dinnerIds.AsReadOnly();

    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }

    public static Host Create(string firstName, string lastName, Url profileImage, UserId userId)
    {
        return new Host(HostId.CreateUnique(),
            firstName,
            lastName,
            profileImage,
            AverageRating.Create(0, 0),
            userId,
            [],
            [],
            DateTime.UtcNow,
            DateTime.UtcNow
        );
    }


}
