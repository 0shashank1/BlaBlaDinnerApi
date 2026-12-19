using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Discovery.Queries.SearchDinners;

public class SearchDinnersQueryHandler(IDinnerRepository dinnerRepository)
    : IRequestHandler<SearchDinnersQuery, ErrorOr<SearchDinnersResult>>
{
    private const int DefaultLimit = 20;
    private const int MaxLimit = 100;
    private const double DefaultRadiusKm = 25;

    public async Task<ErrorOr<SearchDinnersResult>> Handle(SearchDinnersQuery request, CancellationToken cancellationToken)
    {
        if (request.Lat is < -90 or > 90) return Errors.Common.Invalid("Discovery.Lat", "Latitude must be between -90 and 90.");
        if (request.Lng is < -180 or > 180) return Errors.Common.Invalid("Discovery.Lng", "Longitude must be between -180 and 180.");
        if (request.RadiusKm is <= 0 or > 200) return Errors.Common.Invalid("Discovery.RadiusKm", "RadiusKm must be between 0 and 200.");
        if (request.Slots is < 1) return Errors.Common.Invalid("Discovery.Slots", "Slots must be at least 1.");

        var limit = Math.Clamp(request.Limit ?? DefaultLimit, 1, MaxLimit);
        var offset = DecodeCursor(request.Cursor);
        if (offset < 0) return Errors.Common.Invalid("Discovery.Cursor", "Cursor is invalid.");

        var radiusKm = request.RadiusKm ?? DefaultRadiusKm;
        var sort = (request.Sort ?? "soonest").Trim().ToLowerInvariant();
        if (sort is not ("soonest" or "nearest" or "price")) return Errors.Common.Invalid("Discovery.Sort", "Sort must be soonest, nearest, or price.");

        // Only published dinners are discoverable. (BookingClosed also visible if still upcoming.)
        var dinners = (await dinnerRepository.ListPublishedAsync(cancellationToken))
            .Where(d => d.Status == DinnerStatus.Published || d.Status == DinnerStatus.BookingClosed)
            .ToList();

        IEnumerable<(Domain.Dinner.DinnerAggregate.Dinner dinner, double distanceMeters)> projected = dinners
            .Select(d =>
            {
                var distance = (request.Lat.HasValue && request.Lng.HasValue && d.Venue is not null)
                    ? HaversineMeters(request.Lat.Value, request.Lng.Value, d.Venue.PublicArea.ApproximatePoint.Latitude, d.Venue.PublicArea.ApproximatePoint.Longitude)
                    : 0;
                return (dinner: d, distanceMeters: distance);
            });

        if (request.Lat.HasValue && request.Lng.HasValue)
        {
            projected = projected.Where(x => x.dinner.Venue is not null && x.distanceMeters <= radiusKm * 1000);
        }

        if (request.From.HasValue)
            projected = projected.Where(x => x.dinner.Schedule is not null && x.dinner.Schedule.StartAtUtc >= request.From.Value);
        if (request.To.HasValue)
            projected = projected.Where(x => x.dinner.Schedule is not null && x.dinner.Schedule.StartAtUtc <= request.To.Value);
        if (request.Slots.HasValue)
            projected = projected.Where(x => x.dinner.AvailableSlots >= request.Slots.Value);
        if (request.MaxPriceMinorUnits.HasValue)
            projected = projected.Where(x => x.dinner.Pricing is not null && x.dinner.Pricing.PricePerSlot.Amount <= request.MaxPriceMinorUnits.Value);
        if (!string.IsNullOrWhiteSpace(request.BookingMode))
            projected = projected.Where(x => string.Equals(x.dinner.BookingPolicy.Mode.Name, request.BookingMode, StringComparison.OrdinalIgnoreCase));

        if (request.Dietary is { Count: > 0 })
        {
            var wanted = request.Dietary.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim().ToUpperInvariant()).ToHashSet();
            projected = projected.Where(x => wanted.All(tag => x.dinner.DietaryTags.Any(t => t.Name == tag)));
        }

        if (request.Cuisine is { Count: > 0 })
        {
            var wanted = request.Cuisine.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim().ToUpperInvariant()).ToHashSet();
            projected = projected.Where(x => x.dinner.CuisineTags.Any(t => wanted.Contains(t.Value.ToUpperInvariant())));
        }

        projected = sort switch
        {
            "nearest" => projected.OrderBy(x => x.distanceMeters).ThenBy(x => x.dinner.Schedule?.StartAtUtc),
            "price" => projected.OrderBy(x => x.dinner.Pricing?.PricePerSlot.Amount ?? int.MaxValue).ThenBy(x => x.dinner.Schedule?.StartAtUtc),
            _ => projected.OrderBy(x => x.dinner.Schedule?.StartAtUtc).ThenBy(x => x.distanceMeters)
        };

        var list = projected.ToList();
        var page = list.Skip(offset).Take(limit).ToList();
        var nextOffset = offset + page.Count;
        var nextCursor = nextOffset < list.Count ? EncodeCursor(nextOffset) : null;

        return new SearchDinnersResult(
            request.Lat, request.Lng, radiusKm, request.Slots, sort,
            page.Select(x => new DinnerSearchItem(x.dinner, x.distanceMeters)).ToList(),
            nextCursor, limit);
    }

    private static double HaversineMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000;
        static double ToRad(double d) => d * (Math.PI / 180);
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static string EncodeCursor(int offset) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(offset.ToString()));
    private static int DecodeCursor(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor)) return 0;
        try { return int.Parse(System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(cursor))); }
        catch { return -1; }
    }
}
