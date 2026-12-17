using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Services;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Dinner;

public class DinnerPublicationPolicyTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void EnsurePublishable_WithCompleteState_ReturnsSuccess()
    {
        var result = DinnerPublicationPolicy.EnsurePublishable(
            CreateSchedule(Now.AddHours(13)),
            CreateVenue(),
            Capacity.Create(5, 1, 4).Value,
            Pricing.Create(Money.Create(1500, "INR").Value),
            CreateSnapshot(),
            menuIsActive: true,
            Now);

        Assert.False(result.IsError);
    }

    [Fact]
    public void EnsurePublishable_AtMinimumLeadTime_ReturnsSuccess()
    {
        var result = DinnerPublicationPolicy.EnsurePublishable(
            CreateSchedule(Now.AddHours(DinnerPublicationPolicy.MinimumLeadTimeHours)),
            CreateVenue(),
            Capacity.Create(5, 1, 4).Value,
            Pricing.Create(Money.Create(1500, "INR").Value),
            CreateSnapshot(),
            menuIsActive: true,
            Now);

        Assert.False(result.IsError);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EnsurePublishable_WithoutActiveMenuSnapshot_ReturnsMenuError(bool menuIsActive)
    {
        var result = DinnerPublicationPolicy.EnsurePublishable(
            CreateSchedule(Now.AddDays(1)),
            CreateVenue(),
            Capacity.Create(5, 1, 4).Value,
            Pricing.Create(Money.Create(1500, "INR").Value),
            menuIsActive ? null : CreateSnapshot(),
            menuIsActive,
            Now);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.PublicationIncomplete", result.FirstError.Code);
        Assert.Contains("MENU_NOT_ACTIVE", result.FirstError.Description);
    }

    [Fact]
    public void EnsurePublishable_WithoutVenue_ReturnsVenueIncomplete()
    {
        var result = DinnerPublicationPolicy.EnsurePublishable(
            CreateSchedule(Now.AddDays(1)),
            null,
            Capacity.Create(5, 1, 4).Value,
            Pricing.Create(Money.Create(1500, "INR").Value),
            CreateSnapshot(),
            true,
            Now);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.PublicationIncomplete", result.FirstError.Code);
        Assert.Contains("VENUE_INCOMPLETE", result.FirstError.Description);
    }

    [Fact]
    public void EnsurePublishable_WithoutCapacity_ReturnsCapacityRequired()
    {
        var result = DinnerPublicationPolicy.EnsurePublishable(
            CreateSchedule(Now.AddDays(1)),
            CreateVenue(),
            null,
            Pricing.Create(Money.Create(1500, "INR").Value),
            CreateSnapshot(),
            true,
            Now);

        Assert.True(result.IsError);
        Assert.Contains("CAPACITY_REQUIRED", result.FirstError.Description);
    }

    [Fact]
    public void EnsurePublishable_WithoutPricing_ReturnsPriceRequired()
    {
        var result = DinnerPublicationPolicy.EnsurePublishable(
            CreateSchedule(Now.AddDays(1)),
            CreateVenue(),
            Capacity.Create(5, 1, 4).Value,
            null,
            CreateSnapshot(),
            true,
            Now);

        Assert.True(result.IsError);
        Assert.Contains("PRICE_REQUIRED", result.FirstError.Description);
    }

    [Fact]
    public void EnsurePublishable_WithoutSchedule_ReturnsScheduleRequired()
    {
        var result = DinnerPublicationPolicy.EnsurePublishable(
            null,
            CreateVenue(),
            Capacity.Create(5, 1, 4).Value,
            Pricing.Create(Money.Create(1500, "INR").Value),
            CreateSnapshot(),
            true,
            Now);

        Assert.True(result.IsError);
        Assert.Contains("SCHEDULE_REQUIRED", result.FirstError.Description);
    }

    [Fact]
    public void EnsurePublishable_WhenStartIsTooSoon_ReturnsLeadTimeError()
    {
        var result = DinnerPublicationPolicy.EnsurePublishable(
            CreateSchedule(Now.AddHours(DinnerPublicationPolicy.MinimumLeadTimeHours - 1)),
            CreateVenue(),
            Capacity.Create(5, 1, 4).Value,
            Pricing.Create(Money.Create(1500, "INR").Value),
            CreateSnapshot(),
            true,
            Now);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.PublicationIncomplete", result.FirstError.Code);
        Assert.Contains("DINNER_TOO_SOON", result.FirstError.Description);
    }

    private static DinnerSchedule CreateSchedule(DateTime start) =>
        DinnerSchedule.Create(start, start.AddHours(3), "Asia/Kolkata", start.AddHours(-1)).Value;

    private static Venue CreateVenue()
    {
        var address = Address.Create("1 Main St", null, "Indiranagar", "Bengaluru", "KA", "560038", "IN").Value;
        var point = GeoPoint.Create(12.9716, 77.5946).Value;
        return Venue.Create(address, point, PublicArea.Create("Indiranagar", point, 500).Value);
    }

    private static MenuSnapshot CreateSnapshot() =>
        MenuSnapshot.Create(
            "Tasting Menu",
            "Italian",
            Guid.NewGuid(),
            1,
            Now,
            Array.Empty<MenuSectionSnapshot>()).Value;
}
