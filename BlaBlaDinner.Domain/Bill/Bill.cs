using BlaBlaDinner.Domain.Bill.ValueObjects;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.ValueObjects;
using BlaBlaDinner.Domain.Guest.ValueObjects;
using BlaBlaDinner.Domain.Host.ValueObjects;

namespace BlaBlaDinner.Domain.Bill;

public sealed class Bill : AggregateRoot<BillId>
{
    public Bill(BillId id) : base(id)
    {
    }

    public DinnerId DinnerId { get; }

    public GuestId GuestId { get; }

    public HostId HostId { get; }

    public Price Price { get; }

    public DateTime CreatedDateTime { get; }

    public DateTime UpdatedDateTime { get; }


}
