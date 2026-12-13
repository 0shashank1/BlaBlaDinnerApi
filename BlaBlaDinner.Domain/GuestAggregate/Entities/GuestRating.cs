using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
using BlaBlaDinner.Domain.HostAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.GuestAggregate.Entities;


public sealed class GuestRatings : Entity<GuestRatingId>
{
    private GuestRatings(GuestRatingId id,
        HostId hostId,
        DinnerId dinnerId,
        Rating rating,
        DateTime createdDateTime,
        DateTime updatedDateTime
    ): base(id)
    {
        HostId = hostId;
        DinnerId = dinnerId;
        Rating  = rating;
        CreatedDateTime = createdDateTime;
        UpdatedDateTime = updatedDateTime;
    }
    public HostId HostId { get; }

    public DinnerId DinnerId { get; }

    public Rating Rating { get; }

    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }


    public static GuestRatings Create(HostId hostId,
        DinnerId dinnerId,
        Rating rating)
    {
        return new GuestRatings(GuestRatingId.CreateUnique(),
            hostId,
            dinnerId,
            rating,
            DateTime.UtcNow,
            DateTime.UtcNow
        );
    }

}



// {
//     "id": { "value": "00000000-0000-0000-0000-000000000000" },
//     "hostId": { "value": "00000000-0000-0000-0000-000000000000" },
//     "dinnerId": { "value": "00000000-0000-0000-0000-000000000000" },
//     "rating": 4,
//     "createdDateTime": "2020-01-01T00:00:00.0000000Z",
//     "updatedDateTime": "2020-01-01T00:00:00.0000000Z"
// }
