using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Services;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Dinner;

public class VenueAndPolicyValueObjectTests
{
    [Fact]
    public void PublicArea_Create_TrimsLocalityAndKeepsValidRadius()
    {
        var point = GeoPoint.Create(12.9716, 77.5946).Value;

        var result = PublicArea.Create("  Indiranagar  ", point, 500);

        Assert.False(result.IsError);
        Assert.Equal("Indiranagar", result.Value.Locality);
        Assert.Equal(point, result.Value.ApproximatePoint);
        Assert.Equal(500, result.Value.RadiusMeters);
    }

    [Fact]
    public void PublicArea_Create_WithMissingLocality_ReturnsError()
    {
        var result = PublicArea.Create(" ", GeoPoint.Create(12.9716, 77.5946).Value, 500);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.Required", result.FirstError.Code);
    }

    [Theory]
    [InlineData(99)]
    [InlineData(2001)]
    public void PublicArea_Create_WithRadiusOutsideRange_ReturnsError(int radiusMeters)
    {
        var result = PublicArea.Create("Indiranagar", GeoPoint.Create(12.9716, 77.5946).Value, radiusMeters);

        Assert.True(result.IsError);
        Assert.Equal("Dinner.Invalid", result.FirstError.Code);
    }

    [Fact]
    public void Venue_Create_TrimsAccessNotes()
    {
        var address = CreateAddress("Indiranagar");
        var point = GeoPoint.Create(12.9716, 77.5946).Value;
        var publicArea = PublicArea.Create("Indiranagar", point, 500).Value;

        var withNotes = Venue.Create(address, point, publicArea, "  ring the bell  ");
        var withoutNotes = Venue.Create(address, point, publicArea, "   ");

        Assert.Equal("ring the bell", withNotes.AccessNotes);
        Assert.Null(withoutNotes.AccessNotes);
        Assert.Equal(address, withNotes.Address);
        Assert.Equal(point, withNotes.Location);
        Assert.Equal(publicArea, withNotes.PublicArea);
    }

    [Fact]
    public void PublicAreaCalculator_From_FuzzesExactPointAndUsesLocality()
    {
        var address = CreateAddress("Indiranagar");
        var exactPoint = GeoPoint.Create(12.97163, 77.59468).Value;

        var result = PublicAreaCalculator.From(address, exactPoint);

        Assert.False(result.IsError);
        Assert.Equal("Indiranagar", result.Value.Locality);
        Assert.Equal(12.972, result.Value.ApproximatePoint.Latitude, 3);
        Assert.Equal(77.595, result.Value.ApproximatePoint.Longitude, 3);
        Assert.Equal(500, result.Value.RadiusMeters);
        Assert.NotEqual(exactPoint, result.Value.ApproximatePoint);
    }

    [Fact]
    public void PublicAreaCalculator_From_WhenLocalityMissing_UsesCity()
    {
        var address = CreateAddress(null);
        var exactPoint = GeoPoint.Create(12.9716, 77.5946).Value;

        var result = PublicAreaCalculator.From(address, exactPoint, 750);

        Assert.False(result.IsError);
        Assert.Equal("Bengaluru", result.Value.Locality);
        Assert.Equal(750, result.Value.RadiusMeters);
    }

    [Fact]
    public void BookingPolicy_Create_DefaultsTimeoutAndValidatesBounds()
    {
        var defaultPolicy = BookingPolicy.Create(BookingMode.Instant);
        var customPolicy = BookingPolicy.Create(BookingMode.RequiresApproval, 6);

        Assert.False(defaultPolicy.IsError);
        Assert.Equal(BookingMode.Instant, defaultPolicy.Value.Mode);
        Assert.Equal(BookingPolicy.DefaultApprovalTimeoutHours, defaultPolicy.Value.ApprovalTimeoutHours);
        Assert.False(customPolicy.IsError);
        Assert.Equal(6, customPolicy.Value.ApprovalTimeoutHours);

        var tooShort = BookingPolicy.Create(BookingMode.Instant, 0);
        var tooLong = BookingPolicy.Create(BookingMode.Instant, BookingPolicy.MaxApprovalTimeoutHours + 1);
        Assert.True(tooShort.IsError);
        Assert.Equal("Dinner.Invalid", tooShort.FirstError.Code);
        Assert.True(tooLong.IsError);
        Assert.Equal("Dinner.Invalid", tooLong.FirstError.Code);
    }

    [Fact]
    public void CancellationPolicy_Create_AllowsZeroHoursButRejectsNegative()
    {
        var valid = CancellationPolicy.Create(CancellationPolicyType.Flexible, 0);
        var invalid = CancellationPolicy.Create(CancellationPolicyType.Strict, -1);

        Assert.False(valid.IsError);
        Assert.Equal(0, valid.Value.FreeCancellationHoursBeforeStart);
        Assert.True(invalid.IsError);
        Assert.Equal("Dinner.Invalid", invalid.FirstError.Code);
    }

    [Fact]
    public void CuisineTag_Create_TrimsUppercasesAndRejectsBlank()
    {
        var valid = CuisineTag.Create("  hyderabadi ");
        var invalid = CuisineTag.Create(" ");

        Assert.False(valid.IsError);
        Assert.Equal("HYDERABADI", valid.Value.Value);
        Assert.True(invalid.IsError);
        Assert.Equal("Dinner.Required", invalid.FirstError.Code);
    }

    [Fact]
    public void DinnerText_Create_TrimsTitleAndAllowsEmptyDescription()
    {
        var title = DinnerTitle.Create("  Pasta Night  ");
        var description = DinnerDescription.Create(null);
        var tooLongDescription = DinnerDescription.Create(new string('a', DinnerDescription.MaxLength + 1));

        Assert.False(title.IsError);
        Assert.Equal("Pasta Night", title.Value.Value);
        Assert.False(description.IsError);
        Assert.Equal(string.Empty, description.Value.Value);
        Assert.True(DinnerTitle.Create(" ").IsError);
        Assert.True(tooLongDescription.IsError);
        Assert.Equal("Dinner.Invalid", tooLongDescription.FirstError.Code);
    }

    private static Address CreateAddress(string? locality) =>
        Address.Create("1 Main St", null, locality, "Bengaluru", "KA", "560038", "IN").Value;
}
