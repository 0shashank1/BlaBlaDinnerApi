using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
using BlaBlaDinner.Domain.HostAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.GuestAggregate.Entities;


public sealed class GuestRatings : Entity<GuestRatingId>
{
    public GuestRatings(GuestRatingId id) : base(id)
    {
    }

    public HostId HostId { get; }

    public DinnerId DinnerId { get; }

    public Rating Rating { get; }

    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }



}



// {
//     "id": { "value": "00000000-0000-0000-0000-000000000000" },
//     "hostId": { "value": "00000000-0000-0000-0000-000000000000" },
//     "dinnerId": { "value": "00000000-0000-0000-0000-000000000000" },
//     "rating": 4,
//     "createdDateTime": "2020-01-01T00:00:00.0000000Z",
//     "updatedDateTime": "2020-01-01T00:00:00.0000000Z"
// }
