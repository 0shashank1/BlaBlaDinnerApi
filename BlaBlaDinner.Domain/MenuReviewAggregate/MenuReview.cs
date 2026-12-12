using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
using BlaBlaDinner.Domain.HostAggregate.ValueObjects;
using BlaBlaDinner.Domain.MenuAggregate.ValueObjects;
using BlaBlaDinner.Domain.MenuReviewAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.MenuReviewAggregate;

public sealed class MenuReview : AggregateRoot<MenuReviewId>
{
    public MenuReview(MenuReviewId id) : base(id)
    {
    }

    public Rating Rating { get; }

    public Comment Comment { get; }

    public HostId HostId { get; }

    public MenuId MenuId { get; }

    public GuestId GuestId { get; }

    public DinnerId DinnerId { get; }



    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }


}


// {
//     "id": { "value": "00000000-0000-0000-0000-000000000000" },
//     "rating": 4,
//     "comment": "A menu with yummy food",
//     "hostId": { "value": "00000000-0000-0000-0000-000000000000" },
//     "menuId": { "value": "00000000-0000-0000-0000-000000000000" },
//     "guestId": { "value": "00000000-0000-0000-0000-000000000000" },
//     "dinnerId": { "value": "00000000-0000-0000-0000-000000000000" },
//     "createdDateTime": "2020-01-01T00:00:00.0000000Z",
//     "updatedDateTime": "2020-01-01T00:00:00.0000000Z"
// }
