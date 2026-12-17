using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Dinner;

public class CapacityTests
{
    [Fact]
    public void Create_WithValidBounds_ReturnsCapacity()
    {
        var result = Capacity.Create(totalSlots: 10, minSlotsPerBooking: 1, maxSlotsPerBooking: 4);

        Assert.False(result.IsError);
        Assert.Equal(10, result.Value.TotalSlots);
        Assert.Equal(1, result.Value.MinSlotsPerBooking);
        Assert.Equal(4, result.Value.MaxSlotsPerBooking);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public void Create_WithInvalidTotalSlots_ReturnsError(int totalSlots)
    {
        var result = Capacity.Create(totalSlots, minSlotsPerBooking: 1, maxSlotsPerBooking: 1);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void Create_WhenMinGreaterThanMax_ReturnsError()
    {
        var result = Capacity.Create(totalSlots: 10, minSlotsPerBooking: 3, maxSlotsPerBooking: 2);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void Create_WhenMaxGreaterThanTotal_ReturnsError()
    {
        var result = Capacity.Create(totalSlots: 5, minSlotsPerBooking: 1, maxSlotsPerBooking: 6);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void WithTotalSlots_ClampsMaxToNewTotal()
    {
        var capacity = Capacity.Create(totalSlots: 10, minSlotsPerBooking: 1, maxSlotsPerBooking: 8).Value;

        var result = capacity.WithTotalSlots(5);

        Assert.False(result.IsError);
        Assert.Equal(5, result.Value.TotalSlots);
        Assert.Equal(1, result.Value.MinSlotsPerBooking);
        Assert.Equal(5, result.Value.MaxSlotsPerBooking);
    }
}
