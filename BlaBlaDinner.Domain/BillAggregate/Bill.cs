using BlaBlaDinner.Domain.BillAggregate.ValueObjects;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.DinnerAggregate.ValueObjects;
using BlaBlaDinner.Domain.GuestAggregate.ValueObjects;
using BlaBlaDinner.Domain.HostAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.BillAggregate;

public sealed class Bill : AggregateRoot<BillId>
{

    private Bill (BillId id,
        DinnerId dinnerId,
        GuestId guestId,
        HostId hostId,
        Price price,
        DateTime createdDateTime,
        DateTime updatedDateTime
    ) : base(id)
    {
        DinnerId = dinnerId;
        GuestId = guestId;
        HostId = hostId;
        Price = price;
        CreatedDateTime = createdDateTime;
        UpdatedDateTime = updatedDateTime;
    }
    public DinnerId DinnerId { get; }

    public GuestId GuestId { get; }

    public HostId HostId { get; }

    public Price Price { get; }

    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }

    public static Bill Create(DinnerId dinnerId,
        GuestId guestId,
        HostId hostId,
        Price price,
        DateTime createdDateTime,
        DateTime updatedDateTime)
    {
        return new Bill(BillId.CreateUnique(), dinnerId, guestId, hostId, price, createdDateTime, updatedDateTime);
    }


}
