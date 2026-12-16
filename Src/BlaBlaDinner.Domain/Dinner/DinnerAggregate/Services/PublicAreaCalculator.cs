using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.Services;

/// <summary>
/// Fuzzes the exact venue point into a locality-level approximate area before publication.
/// The exact point and address never leave the Dinner context.
/// </summary>
public static class PublicAreaCalculator
{
    /// <summary>Rounding to 3 decimals keeps the pin within roughly 110 m of the real point.</summary>
    private const int DecimalPlaces = 3;

    public static PublicArea From(Address address, GeoPoint exactPoint, int radiusMeters = 500) =>
        PublicArea.Create(
            address.Locality ?? address.City,
            GeoPoint.Create(
                Math.Round(exactPoint.Latitude, DecimalPlaces, MidpointRounding.AwayFromZero),
                Math.Round(exactPoint.Longitude, DecimalPlaces, MidpointRounding.AwayFromZero)),
            radiusMeters);
}
