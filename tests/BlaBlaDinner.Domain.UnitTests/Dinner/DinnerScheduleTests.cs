using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Dinner;

public class DinnerScheduleTests
{
    [Fact]
    public void Create_WithValidTimes_ReturnsScheduleInUtc()
    {
        var start = new DateTime(2026, 6, 1, 18, 0, 0, DateTimeKind.Local);
        var end = start.AddHours(3);
        var closes = start.AddHours(-2);

        var result = DinnerSchedule.Create(start, end, "Asia/Kolkata", closes);

        Assert.False(result.IsError);
        Assert.Equal(start.ToUniversalTime(), result.Value.StartAtUtc);
        Assert.Equal(end.ToUniversalTime(), result.Value.EndAtUtc);
        Assert.Equal(closes.ToUniversalTime(), result.Value.BookingClosesAtUtc);
        Assert.Equal("Asia/Kolkata", result.Value.TimeZone);
    }

    [Fact]
    public void Create_WhenStartIsNotBeforeEnd_ReturnsError()
    {
        var start = DateTime.UtcNow.AddDays(1);

        var result = DinnerSchedule.Create(start, start, "UTC", start.AddHours(-1));

        Assert.True(result.IsError);
        Assert.Equal("Dinner.Invalid", result.FirstError.Code);
        Assert.Contains("startAt", result.FirstError.Description, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Create_WhenBookingClosesAfterStart_ReturnsError()
    {
        var start = DateTime.UtcNow.AddDays(1);

        var result = DinnerSchedule.Create(start, start.AddHours(2), "UTC", start.AddMinutes(1));

        Assert.True(result.IsError);
        Assert.Equal("Dinner.Invalid", result.FirstError.Code);
        Assert.Contains("bookingClosesAt", result.FirstError.Description, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Create_WhenTimeZoneMissing_ReturnsError()
    {
        var start = DateTime.UtcNow.AddDays(1);

        var result = DinnerSchedule.Create(start, start.AddHours(2), " ", start.AddHours(-1));

        Assert.True(result.IsError);
        Assert.Equal("Dinner.Required", result.FirstError.Code);
    }
}
