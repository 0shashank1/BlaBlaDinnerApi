using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;

/// <summary>
/// Locality-level approximation derived from the exact address/point. This is the only venue
/// representation published to Discovery and included in DinnerPublished.
/// </summary>
public sealed class PublicArea : ValueObject
{
    public string Locality { get; }
    public GeoPoint ApproximatePoint { get; }
    public int RadiusMeters { get; }

    private PublicArea()
    {
        Locality = default!;
        ApproximatePoint = default!;
    }

    private PublicArea(string locality, GeoPoint approximatePoint, int radiusMeters)
    {
        Locality = locality;
        ApproximatePoint = approximatePoint;
        RadiusMeters = radiusMeters;
    }

    public static ErrorOr<PublicArea> Create(string locality, GeoPoint approximatePoint, int radiusMeters)
    {
        if (string.IsNullOrWhiteSpace(locality))
        {
            return Errors.Dinner.Required("Locality");
        }

        if (radiusMeters is < 100 or > 2000)
        {
            return Errors.Dinner.Invalid("Radius", "Radius must be between 100 and 2000 metres.");
        }

        return new PublicArea(locality.Trim(), approximatePoint, radiusMeters);
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Locality;
        yield return ApproximatePoint;
        yield return RadiusMeters;
    }
}

/// <summary>
/// Full private venue: exact Address + exact GeoPoint + derived PublicArea + optional access notes.
/// The exact fields are never published (privacy boundary, Architecture §6).
/// </summary>
public sealed class Venue : ValueObject
{
    public Address Address { get; }
    public GeoPoint Location { get; }
    public PublicArea PublicArea { get; }
    public string? AccessNotes { get; }

    private Venue()
    {
        Address = default!;
        Location = default!;
        PublicArea = default!;
    }

    private Venue(Address address, GeoPoint location, PublicArea publicArea, string? accessNotes)
    {
        Address = address;
        Location = location;
        PublicArea = publicArea;
        AccessNotes = accessNotes;
    }

    public static Venue Create(
        Address address,
        GeoPoint location,
        PublicArea publicArea,
        string? accessNotes = null) =>
        new(address, location, publicArea,
            string.IsNullOrWhiteSpace(accessNotes) ? null : accessNotes.Trim());

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Address;
        yield return Location;
        yield return PublicArea;
        yield return AccessNotes ?? string.Empty;
    }
}
