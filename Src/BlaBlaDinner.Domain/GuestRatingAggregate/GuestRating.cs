using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
using BlaBlaDinner.Domain.GuestRatingAggregate.ValueObjects;
using BlaBlaDinner.Domain.HostAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.GuestRatingAggregate;


public sealed class GuestRating : AggregateRoot<GuestRatingId>
{

    private GuestRating() {}
    private GuestRating(GuestRatingId id,
        HostId hostId,
        GuestId guestId,
        DinnerId dinnerId,
        Rating rating,
        DateTime createdDateTime,
        DateTime updatedDateTime
    ) : base(id)
    {
        HostId = hostId;
        GuestId = guestId;
        DinnerId = dinnerId;
        Rating  = rating;
        CreatedDateTime = createdDateTime;
        UpdatedDateTime = updatedDateTime;
    }
    public HostId HostId { get; private set; } = default!;

    public GuestId GuestId { get; private set; } = default!;

    public DinnerId DinnerId { get; private set; } = default!;

    public Rating Rating { get; private set; } = default!;

    public DateTime CreatedDateTime { get; private set; }

    public DateTime UpdatedDateTime { get; private set; }


    public static GuestRating Create(HostId hostId,
        GuestId guestId,
        DinnerId dinnerId,
        Rating rating)
    {
        return new GuestRating(GuestRatingId.CreateUnique(),
            hostId,
            guestId,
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
