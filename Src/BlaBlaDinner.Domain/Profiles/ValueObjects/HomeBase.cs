using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Profiles.ValueObjects;

/// <summary>Locality-level home base — never an exact venue address.</summary>
public sealed class HomeBase : ValueObject
{
    public string City { get; }
    public string? Region { get; }
    public string CountryCode { get; }

    private HomeBase(string city, string? region, string countryCode)
    {
        City = city;
        Region = region;
        CountryCode = countryCode;
    }

    public static HomeBase Create(string city, string? region, string countryCode)
    {
        if (string.IsNullOrWhiteSpace(city))
        {
            throw new ArgumentException("City is required.", nameof(city));
        }

        if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Trim().Length != 2)
        {
            throw new ArgumentException("Country code must be an ISO-3166-1 alpha-2 code.", nameof(countryCode));
        }

        return new HomeBase(
            city.Trim(),
            string.IsNullOrWhiteSpace(region) ? null : region.Trim(),
            countryCode.Trim().ToUpperInvariant());
    }

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return City;
        yield return Region ?? string.Empty;
        yield return CountryCode;
    }
}
