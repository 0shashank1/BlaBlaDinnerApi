using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;
using BlaBlaDinner.Domain.UserAggregate;

namespace BlaBlaDinner.Domain.HostAggregate;

public sealed class Host : AggregateRoot<HostId>
{

    public Host(HostId id) : base(id)
    {
    }

    public string FirstName { get; }

    public string LastName { get; }

    public Url ProfileImage { get; }

    public Rating AverageRating { get; }

    public UserId UserId { get; }

    private readonly List<MenuId> _menuIds = new();

    private readonly List<DinnerId> _dinnerIds = new();

    public IReadOnlyList<MenuId> MenuIds => _menuIds.AsReadOnly();

    public IReadOnlyList<DinnerId> DinnerIds => _dinnerIds.AsReadOnly();

    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }




}
