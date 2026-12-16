using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;
using DomainErrors = BlaBlaDinner.Domain.Common.Errors.Errors;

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

    public static ErrorOr<GeoPoint> Create(double latitude, double longitude)
    {
        if (latitude is < -90 or > 90)
        {
            return DomainErrors.Common.Invalid("Common.Latitude", "Latitude must be between -90 and 90.");
        }

        if (longitude is < -180 or > 180)
        {
            return DomainErrors.Common.Invalid("Common.Longitude", "Longitude must be between -180 and 180.");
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
