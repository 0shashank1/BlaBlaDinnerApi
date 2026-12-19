using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Common.ValueObjects;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;

namespace BlaBlaDinner.Application.Dinners.Common;

internal static class DinnerParsing
{
    public static ErrorOr<Address> ParseAddress(string line1, string? line2, string? locality, string city, string? region, string? postalCode, string countryCode)
        => Address.Create(line1, line2, locality, city, region, postalCode, countryCode);

    public static ErrorOr<GeoPoint> ParseGeoPoint(double latitude, double longitude)
        => GeoPoint.Create(latitude, longitude);

    public static ErrorOr<Money> ParseMoney(int amount, string currency)
        => Money.Create(amount, currency);

    public static ErrorOr<BookingMode> ParseBookingMode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return BookingMode.Instant;
        var parsed = Enumeration.FromName<BookingMode>(value.Trim().ToUpperInvariant());
        return parsed.IsError ? Errors.Booking.UnknownBookingMode : parsed.Value;
    }

    public static ErrorOr<CancellationPolicyType> ParseCancellationPolicyType(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return CancellationPolicyType.Moderate;
        var parsed = Enumeration.FromName<CancellationPolicyType>(value.Trim().ToUpperInvariant());
        return parsed.IsError ? Errors.Booking.UnknownCancellationPolicyType : parsed.Value;
    }

    public static ErrorOr<IReadOnlyList<DietaryTag>> ParseDietaryTags(IReadOnlyList<string>? values) =>
        ParseEnumList<DietaryTag>(values, "Dietary tag", Errors.Dinner.Invalid("Dietary tag", "Unknown dietary tag."));

    public static ErrorOr<IReadOnlyList<CuisineTag>> ParseCuisineTags(IReadOnlyList<string>? values)
    {
        var result = new List<CuisineTag>();
        foreach (var value in values ?? [])
        {
            if (string.IsNullOrWhiteSpace(value)) return Errors.Dinner.Invalid("Cuisine tag", "Cuisine tag cannot be empty.");
            var tag = CuisineTag.Create(value);
            if (tag.IsError) return tag.Errors;
            result.Add(tag.Value);
        }
        return result;
    }

    private static ErrorOr<IReadOnlyList<T>> ParseEnumList<T>(IReadOnlyList<string>? values, string field, Error unknown) where T : Enumeration
    {
        var result = new List<T>();
        foreach (var value in values ?? [])
        {
            if (string.IsNullOrWhiteSpace(value)) return Errors.Dinner.Invalid(field, $"{field} cannot be empty.");
            var parsed = Enumeration.FromName<T>(value.Trim().ToUpperInvariant());
            if (parsed.IsError) return unknown;
            result.Add(parsed.Value);
        }
        return result;
    }
}
