using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Common.ValueObjects;

/// <summary>Shared kernel: WGS-84 coordinate, lat ∈ [-90,90], lon ∈ [-180,180].</summary>
public sealed class GeoPoint : ValueObject
{
    public double Latitude { get; }
    public double Longitude { get; }

    private GeoPoint(double latitude, double longitude)
    {
        Latitude = latitude;
        Longitude = longitude;
    }

    public static GeoPoint Create(double latitude, double longitude)
    {
        if (latitude is < -90 or > 90)
        {
            throw new ArgumentException("Latitude must be between -90 and 90.", nameof(latitude));
        }

        if (longitude is < -180 or > 180)
        {
            throw new ArgumentException("Longitude must be between -180 and 180.", nameof(longitude));
        }

        return new GeoPoint(latitude, longitude);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Math.Round(Latitude, 7);
        yield return Math.Round(Longitude, 7);
    }

    public override string ToString() => $"({Latitude:F6}, {Longitude:F6})";
}
