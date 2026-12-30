using System.Text;
using System.Text.Json;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Common.Errors;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Discovery.Queries.SearchDinners;

public class SearchDinnersQueryHandler(IDinnerSearchRepository dinnerSearchRepository)
    : IRequestHandler<SearchDinnersQuery, ErrorOr<SearchDinnersResult>>
{
    private const int DefaultLimit = 20;
    private const int MaxLimit = 100;
    private const double DefaultRadiusKm = 25;
    private const double MaxRadiusKm = 200;
    private const int MaxTagFilters = 20;

    private static readonly JsonSerializerOptions CursorJsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ErrorOr<SearchDinnersResult>> Handle(
        SearchDinnersQuery request,
        CancellationToken cancellationToken)
    {
        var validation = Validate(request);
        if (validation.IsError)
        {
            return validation.Errors;
        }

        var sort = ParseSort(request.Sort);
        var limit = Math.Clamp(request.Limit ?? DefaultLimit, 1, MaxLimit);
        var radiusKm = request.RadiusKm ?? DefaultRadiusKm;

        var cursor = DecodeCursor(request.Cursor);
        if (cursor.IsError)
        {
            return cursor.Errors;
        }

        if (cursor.Value is not null && cursor.Value.Sort != sort)
        {
            return Errors.Common.Invalid("Discovery.Cursor", "Cursor does not match the requested sort.");
        }

        var criteria = new DinnerSearchCriteria(
            Latitude: request.Lat,
            Longitude: request.Lng,
            RadiusKm: radiusKm,
            FromUtc: NormalizeUtc(request.From),
            ToUtc: NormalizeUtc(request.To),
            RequiredSlots: request.Slots,
            MaxPriceMinorUnits: request.MaxPriceMinorUnits,
            DietaryTags: NormalizeTags(request.Dietary),
            CuisineTags: NormalizeTags(request.Cuisine),
            BookingMode: NormalizeBookingMode(request.BookingMode),
            Sort: sort,
            Limit: limit,
            Cursor: cursor.Value);

        var page = await dinnerSearchRepository.SearchPublishedAsync(criteria, cancellationToken);

        return new SearchDinnersResult(
            request.Lat,
            request.Lng,
            radiusKm,
            request.Slots,
            ToWireSort(sort),
            page.Items.Select(ToItem).ToList(),
            EncodeCursor(page.NextCursor),
            limit);
    }

    private static ErrorOr<Success> Validate(SearchDinnersQuery request)
    {
        if (request.Lat is < -90 or > 90)
        {
            return Errors.Common.Invalid("Discovery.Lat", "Latitude must be between -90 and 90.");
        }

        if (request.Lng is < -180 or > 180)
        {
            return Errors.Common.Invalid("Discovery.Lng", "Longitude must be between -180 and 180.");
        }

        if (request.Lat.HasValue != request.Lng.HasValue)
        {
            return Errors.Common.Invalid("Discovery.Point", "Latitude and longitude must be provided together.");
        }

        if (request.RadiusKm is <= 0 or > MaxRadiusKm)
        {
            return Errors.Common.Invalid("Discovery.RadiusKm", $"RadiusKm must be between 0 and {MaxRadiusKm}.");
        }

        if (request.Slots is < 1)
        {
            return Errors.Common.Invalid("Discovery.Slots", "Slots must be at least 1.");
        }

        if (request.MaxPriceMinorUnits is < 0)
        {
            return Errors.Common.Invalid("Discovery.MaxPrice", "Max price must not be negative.");
        }

        if (request.From.HasValue && request.To.HasValue && request.From.Value > request.To.Value)
        {
            return Errors.Common.Invalid("Discovery.DateRange", "'from' must be earlier than or equal to 'to'.");
        }

        if (request.Limit is < 1 or > MaxLimit)
        {
            return Errors.Common.Invalid("Discovery.Limit", $"Limit must be between 1 and {MaxLimit}.");
        }

        if (CountTags(request.Dietary) > MaxTagFilters || CountTags(request.Cuisine) > MaxTagFilters)
        {
            return Errors.Common.Invalid("Discovery.Tags", $"At most {MaxTagFilters} tag filters are allowed per field.");
        }

        if (!string.IsNullOrWhiteSpace(request.BookingMode) &&
            request.BookingMode.Trim().ToUpperInvariant() is not ("INSTANT" or "REQUIRES_APPROVAL"))
        {
            return Errors.Common.Invalid("Discovery.BookingMode", "Booking mode must be INSTANT or REQUIRES_APPROVAL.");
        }

        var sort = ParseSortOrNull(request.Sort);
        if (sort is null)
        {
            return Errors.Common.Invalid("Discovery.Sort", "Sort must be soonest, nearest, or price.");
        }

        if (sort == DinnerSearchSort.Nearest && (request.Lat is null || request.Lng is null))
        {
            return Errors.Common.Invalid("Discovery.Sort", "Sort 'nearest' requires lat and lng.");
        }

        return Result.Success;
    }

    private static DinnerSearchSort ParseSort(string? sort) =>
        ParseSortOrNull(sort) ?? DinnerSearchSort.Soonest;

    private static DinnerSearchSort? ParseSortOrNull(string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort))
        {
            return DinnerSearchSort.Soonest;
        }

        return sort.Trim().ToLowerInvariant() switch
        {
            "soonest" => DinnerSearchSort.Soonest,
            "nearest" => DinnerSearchSort.Nearest,
            "price" => DinnerSearchSort.Price,
            _ => null
        };
    }

    private static string ToWireSort(DinnerSearchSort sort) => sort switch
    {
        DinnerSearchSort.Nearest => "nearest",
        DinnerSearchSort.Price => "price",
        _ => "soonest"
    };

    private static string? NormalizeBookingMode(string? bookingMode) =>
        string.IsNullOrWhiteSpace(bookingMode) ? null : bookingMode.Trim().ToUpperInvariant();

    private static IReadOnlyCollection<string> NormalizeTags(List<string>? tags) =>
        tags is null
            ? Array.Empty<string>()
            : tags
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Select(tag => tag.Trim().ToUpperInvariant())
                .Distinct(StringComparer.Ordinal)
                .ToArray();

    private static int CountTags(List<string>? tags) =>
        tags?.Count(tag => !string.IsNullOrWhiteSpace(tag)) ?? 0;

    private static DateTime? NormalizeUtc(DateTime? value)
    {
        if (value is null)
        {
            return null;
        }

        return value.Value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
        };
    }

    private static DinnerSearchItem ToItem(DinnerSearchProjection projection) => new(
        projection.DinnerId,
        projection.Title,
        projection.DistanceMeters,
        projection.PublicAreaLocality,
        projection.PublicAreaLatitude,
        projection.PublicAreaLongitude,
        projection.PublicAreaRadiusMeters,
        projection.StartAtUtc,
        projection.TimeZone,
        projection.PriceMinorUnits,
        projection.PriceCurrency,
        projection.AvailableSlots,
        projection.BookingMode,
        projection.CuisineTags,
        projection.DietaryTags);

    private static string? EncodeCursor(DinnerSearchCursor? cursor)
    {
        if (cursor is null)
        {
            return null;
        }

        var payload = new CursorPayload(
            ToWireSort(cursor.Sort),
            cursor.StartAtUtc,
            cursor.DistanceMeters,
            cursor.PriceMinorUnits,
            cursor.DinnerId);

        return Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(payload, CursorJsonOptions));
    }

    private static ErrorOr<DinnerSearchCursor?> DecodeCursor(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor))
        {
            return (DinnerSearchCursor?)null;
        }

        try
        {
            var bytes = Convert.FromBase64String(cursor);
            var payload = JsonSerializer.Deserialize<CursorPayload>(bytes, CursorJsonOptions);
            if (payload is null || payload.DinnerId == Guid.Empty)
            {
                return InvalidCursor();
            }

            var sort = ParseSortOrNull(payload.Sort);
            if (sort is null)
            {
                return InvalidCursor();
            }

            if (!IsCursorShapeValid(sort.Value, payload))
            {
                return InvalidCursor();
            }

            return new DinnerSearchCursor(
                sort.Value,
                payload.StartAtUtc,
                payload.DistanceMeters,
                payload.PriceMinorUnits,
                payload.DinnerId);
        }
        catch (Exception ex) when (ex is FormatException or JsonException or NotSupportedException)
        {
            return InvalidCursor();
        }
    }

    private static bool IsCursorShapeValid(DinnerSearchSort sort, CursorPayload payload) => sort switch
    {
        DinnerSearchSort.Nearest => payload.DistanceMeters.HasValue && payload.StartAtUtc.HasValue,
        DinnerSearchSort.Price => payload.PriceMinorUnits.HasValue && payload.StartAtUtc.HasValue,
        _ => payload.StartAtUtc.HasValue
    };

    private static ErrorOr<DinnerSearchCursor?> InvalidCursor() =>
        Errors.Common.Invalid("Discovery.Cursor", "Cursor is invalid.");

    private sealed record CursorPayload(
        string Sort,
        DateTime? StartAtUtc,
        double? DistanceMeters,
        int? PriceMinorUnits,
        Guid DinnerId);
}
