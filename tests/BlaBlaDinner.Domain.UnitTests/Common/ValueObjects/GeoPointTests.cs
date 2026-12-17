using BlaBlaDinner.Domain.Common.ValueObjects;

namespace BlaBlaDinner.Domain.UnitTests.Common.ValueObjects;

public class GeoPointTests
{
    [Fact]
    public void Create_WithValidCoordinates_ReturnsGeoPoint()
    {
        var result = GeoPoint.Create(28.613939, 77.209021);

        Assert.False(result.IsError);
        Assert.Equal(28.613939, result.Value.Latitude);
        Assert.Equal(77.209021, result.Value.Longitude);
    }

    [Theory]
    [InlineData(-91, 0)]
    [InlineData(91, 0)]
    public void Create_WithInvalidLatitude_ReturnsError(double lat, double lon)
    {
        var result = GeoPoint.Create(lat, lon);

        Assert.True(result.IsError);
        Assert.Equal("Common.Latitude", result.FirstError.Code);
    }

    [Theory]
    [InlineData(0, -181)]
    [InlineData(0, 181)]
    public void Create_WithInvalidLongitude_ReturnsError(double lat, double lon)
    {
        var result = GeoPoint.Create(lat, lon);

        Assert.True(result.IsError);
        Assert.Equal("Common.Longitude", result.FirstError.Code);
    }

    [Fact]
    public void Equality_UsesRoundedCoordinates()
    {
        var a = GeoPoint.Create(12.123456789, 77.00000001).Value;
        var b = GeoPoint.Create(12.123456789, 77.00000001).Value;

        Assert.Equal(a, b);
    }
}
