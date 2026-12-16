using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using ErrorOr;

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

    public static HomeBase Unknown => new("Unknown", null, "IN");

    public static ErrorOr<HomeBase> Create(string city, string? region, string countryCode)
    {
        if (string.IsNullOrWhiteSpace(city))
        {
            return Errors.Profile.Required("City");
        }

        if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Trim().Length != 2)
        {
            return Errors.Profile.Invalid("Country code", "Country code must be an ISO-3166-1 alpha-2 code.");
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
