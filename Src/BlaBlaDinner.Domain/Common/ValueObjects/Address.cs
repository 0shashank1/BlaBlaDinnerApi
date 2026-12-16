using BlaBlaDinner.Domain.Common.Models;

namespace BlaBlaDinner.Domain.Common.ValueObjects;

/// <summary>
/// Shared kernel: physical address. Line1, city and country code are required; the exact address
/// is private to the Dinner context and is never published to Discovery (Shared Kernel §2).
/// </summary>
public sealed class Address : ValueObject
{
    public string Line1 { get; }
    public string? Line2 { get; }
    public string? Locality { get; }
    public string City { get; }
    public string? Region { get; }
    public string? PostalCode { get; }
    public string CountryCode { get; }

    private Address(
        string line1,
        string? line2,
        string? locality,
        string city,
        string? region,
        string? postalCode,
        string countryCode)
    {
        Line1 = line1;
        Line2 = line2;
        Locality = locality;
        City = city;
        Region = region;
        PostalCode = postalCode;
        CountryCode = countryCode;
    }

    public static Address Create(
        string line1,
        string? line2,
        string? locality,
        string city,
        string? region,
        string? postalCode,
        string countryCode)
    {
        if (string.IsNullOrWhiteSpace(line1) || line1.Trim().Length > 120)
        {
            throw new ArgumentException("Address line1 is required (max 120 chars).", nameof(line1));
        }

        if (string.IsNullOrWhiteSpace(city) || city.Trim().Length > 80)
        {
            throw new ArgumentException("City is required (max 80 chars).", nameof(city));
        }

        if (string.IsNullOrWhiteSpace(countryCode) || countryCode.Trim().Length != 2 ||
            !countryCode.Trim().All(char.IsAsciiLetter))
        {
            throw new ArgumentException("Country code must be an ISO-3166-1 alpha-2 code.", nameof(countryCode));
        }

        return new Address(
            line1.Trim(),
            TrimOrNull(line2),
            TrimOrNull(locality),
            city.Trim(),
            TrimOrNull(region),
            TrimOrNull(postalCode),
            countryCode.Trim().ToUpperInvariant());
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public override IEnumerable<object> GetEqualityComponents()
    {
        yield return Line1;
        yield return Line2 ?? string.Empty;
        yield return Locality ?? string.Empty;
        yield return City;
        yield return Region ?? string.Empty;
        yield return PostalCode ?? string.Empty;
        yield return CountryCode;
    }
}
