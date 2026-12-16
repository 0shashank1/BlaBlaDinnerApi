using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.Services;

/// <summary>
/// Fuzzes the exact venue point into a locality-level approximate area before publication.
/// The exact point and address never leave the Dinner context.
/// </summary>
public static class PublicAreaCalculator
{
    /// <summary>Rounding to 3 decimals keeps the pin within roughly 110 m of the real point.</summary>
    private const int DecimalPlaces = 3;

    public static ErrorOr<PublicArea> From(Address address, GeoPoint exactPoint, int radiusMeters = 500)
    {
        var approximatePoint = GeoPoint.Create(
            Math.Round(exactPoint.Latitude, DecimalPlaces, MidpointRounding.AwayFromZero),
            Math.Round(exactPoint.Longitude, DecimalPlaces, MidpointRounding.AwayFromZero));

        if (approximatePoint.IsError)
        {
            return approximatePoint.Errors;
        }

        return PublicArea.Create(
            address.Locality ?? address.City,
            approximatePoint.Value,
            radiusMeters);
    }
}
