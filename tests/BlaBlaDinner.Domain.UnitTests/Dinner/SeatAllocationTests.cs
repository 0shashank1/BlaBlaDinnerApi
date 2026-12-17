using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Entities;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Dinner;

public class SeatAllocationTests
{
    [Fact]
    public void Reserve_CreatesReservedAllocation()
    {
        var bookingId = BookingId.Create(Guid.NewGuid()).Value;
        var guestId = GuestId.Create(Guid.NewGuid()).Value;
        var now = DateTime.UtcNow;

        var allocation = SeatAllocation.Reserve(bookingId, guestId, slots: 2, now);

        Assert.NotEqual(Guid.Empty, allocation.Id.Value);
        Assert.Equal(bookingId, allocation.BookingId);
        Assert.Equal(guestId, allocation.GuestId);
        Assert.Equal(2, allocation.Slots);
        Assert.Equal(AllocationStatus.Reserved, allocation.Status);
        Assert.True(allocation.IsReserved);
        Assert.Equal(now, allocation.ReservedAtUtc);
        Assert.Null(allocation.ReleasedAtUtc);
    }

    [Fact]
    public void Release_WhenReserved_ReleasesAllocation()
    {
        var allocation = SeatAllocation.Reserve(
            BookingId.Create(Guid.NewGuid()).Value,
            GuestId.Create(Guid.NewGuid()).Value,
            2,
            DateTime.UtcNow.AddMinutes(-5));
        var releasedAt = DateTime.UtcNow;

        var changed = allocation.Release(releasedAt);

        Assert.True(changed);
        Assert.False(allocation.IsReserved);
        Assert.Equal(AllocationStatus.Released, allocation.Status);
        Assert.Equal(releasedAt, allocation.ReleasedAtUtc);
    }

    [Fact]
    public void Release_WhenAlreadyReleased_IsIdempotent()
    {
        var allocation = SeatAllocation.Reserve(
            BookingId.Create(Guid.NewGuid()).Value,
            GuestId.Create(Guid.NewGuid()).Value,
            1,
            DateTime.UtcNow.AddMinutes(-5));
        var firstRelease = DateTime.UtcNow.AddMinutes(-1);
        allocation.Release(firstRelease);

        var changed = allocation.Release(DateTime.UtcNow);

        Assert.False(changed);
        Assert.Equal(firstRelease, allocation.ReleasedAtUtc);
        Assert.Equal(AllocationStatus.Released, allocation.Status);
    }
}
