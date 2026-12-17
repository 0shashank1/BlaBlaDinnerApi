using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Dinner;

public class DinnerIdentifierTests
{
    [Fact]
    public void UniqueIds_GenerateNonEmptyValues()
    {
        Assert.NotEqual(Guid.Empty, DinnerId.CreateUnique().Value);
        Assert.NotEqual(Guid.Empty, AllocationId.CreateUnique().Value);
    }

    [Fact]
    public void IdentityValues_Create_RejectsEmptyGuids()
    {
        Assert.True(DinnerId.Create(Guid.Empty).IsError);
        Assert.True(AllocationId.Create(Guid.Empty).IsError);
        Assert.True(HostId.Create(Guid.Empty).IsError);
        Assert.True(BookingId.Create(Guid.Empty).IsError);
        Assert.True(GuestId.Create(Guid.Empty).IsError);
    }

    [Fact]
    public void Rehydrate_PreservesValueAndValueEquality()
    {
        var value = Guid.NewGuid();

        Assert.Equal(DinnerId.Create(value).Value, DinnerId.Rehydrate(value));
        Assert.Equal(HostId.Create(value).Value, HostId.Rehydrate(value));
        Assert.Equal(BookingId.Create(value).Value, BookingId.Rehydrate(value));
        Assert.Equal(GuestId.Create(value).Value, GuestId.Rehydrate(value));
    }
}
