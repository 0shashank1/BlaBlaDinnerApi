using System.Text;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

/// <summary>
/// Postgres-backed dinner discovery query. Filtering, ordering, distance calculation and
/// keyset pagination are executed in SQL so btree and GIN indexes are used rather than
/// scanning and filtering domain aggregates in memory.
/// </summary>
public sealed class DinnerSearchRepository(
    BlaBlaDinnerDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IDinnerSearchRepository
{
    private static readonly string[] DiscoverableStatuses =
    [
        nameof(DinnerStatus.Published),
        nameof(DinnerStatus.BookingClosed)
    ];

    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;
    private readonly IDateTimeProvider _dateTimeProvider = dateTimeProvider;

    public async Task<DinnerSearchPage> SearchPublishedAsync(
        DinnerSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        if (criteria.Limit < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(criteria.Limit), "Limit must be positive.");
        }

        var parameters = new List<NpgsqlParameter>();
        var nowUtc = _dateTimeProvider.UtcNow;
        var hasOrigin = criteria.Latitude.HasValue && criteria.Longitude.HasValue;
        var originLatitude = criteria.Latitude ?? 0d;
        var originLongitude = criteria.Longitude ?? 0d;

        var inner = new StringBuilder();
        AppendSelect(inner, parameters, hasOrigin, originLatitude, originLongitude);
        AppendFromAndBaseFilters(inner, parameters, nowUtc);
        if (hasOrigin)
        {
            AppendBoundingBoxFilter(inner, parameters, criteria.RadiusKm, originLatitude, originLongitude);
        }
        AppendOptionalFilters(inner, parameters, criteria);

        var sql = new StringBuilder();
        sql.AppendLine("SELECT * FROM (");
        sql.Append(inner);
        sql.AppendLine(") AS search");
        sql.AppendLine("WHERE 1 = 1");
        if (hasOrigin)
        {
            var radiusMeters = AddParam(parameters, "radiusMeters", NpgsqlDbType.Double, criteria.RadiusKm * 1000d);
            sql.AppendLine($"  AND \"DistanceMeters\" <= {radiusMeters}");
        }
        AppendCursorFilter(sql, parameters, criteria);
        AppendOrderBy(sql, criteria.Sort, hasOrigin);
        AppendLimit(sql, parameters, criteria.Limit);

        var rows = await _dbContext.Database
            .SqlQueryRaw<DinnerSearchRow>(sql.ToString(), parameters.ToArray())
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var hasMore = rows.Count > criteria.Limit;
        var pageRows = hasMore ? rows.Take(criteria.Limit).ToList() : rows;
        var items = pageRows.Select(row => row.ToProjection()).ToList();
        var nextCursor = hasMore && pageRows.Count > 0
            ? BuildNextCursor(criteria.Sort, pageRows[^1])
            : null;

        return new DinnerSearchPage(items, nextCursor);
    }

    private static void AppendSelect(
        StringBuilder sql,
        List<NpgsqlParameter> parameters,
        bool hasOrigin,
        double originLatitude,
        double originLongitude)
    {
        sql.AppendLine("SELECT");
        sql.AppendLine("  d.\"Id\" AS \"DinnerId\",");
        sql.AppendLine("  d.\"Title\",");
        if (hasOrigin)
        {
            var lat = AddParam(parameters, "originLat", NpgsqlDbType.Double, originLatitude);
            var lng = AddParam(parameters, "originLng", NpgsqlDbType.Double, originLongitude);
            sql.AppendLine("  6371000.0 * 2.0 * ASIN(SQRT(");
            sql.AppendLine("    POWER(SIN(RADIANS(d.\"VenuePublicAreaApproximateLatitude\" - " + lat + ") / 2.0), 2) +");
            sql.AppendLine("    COS(RADIANS(" + lat + ")) * COS(RADIANS(d.\"VenuePublicAreaApproximateLatitude\")) *");
            sql.AppendLine("    POWER(SIN(RADIANS(d.\"VenuePublicAreaApproximateLongitude\" - " + lng + ") / 2.0), 2)");
            sql.AppendLine("  )) AS \"DistanceMeters\",");
        }
        else
        {
            sql.AppendLine("  0::double precision AS \"DistanceMeters\",");
        }

        sql.AppendLine("  d.\"VenuePublicAreaLocality\" AS \"PublicAreaLocality\",");
        sql.AppendLine("  d.\"VenuePublicAreaApproximateLatitude\" AS \"PublicAreaLatitude\",");
        sql.AppendLine("  d.\"VenuePublicAreaApproximateLongitude\" AS \"PublicAreaLongitude\",");
        sql.AppendLine("  d.\"VenuePublicAreaRadiusMeters\" AS \"PublicAreaRadiusMeters\",");
        sql.AppendLine("  d.\"ScheduleStartAtUtc\" AS \"StartAtUtc\",");
        sql.AppendLine("  d.\"ScheduleTimeZone\" AS \"TimeZone\",");
        sql.AppendLine("  CAST(d.\"PricingAmount\" AS integer) AS \"PriceMinorUnits\",");
        sql.AppendLine("  d.\"PricingCurrency\" AS \"PriceCurrency\",");
        sql.AppendLine("  (d.\"CapacityTotalSlots\" - COALESCE(res.\"ReservedSlots\", 0))::integer AS \"AvailableSlots\",");
        sql.AppendLine("  d.\"BookingPolicyMode\" AS \"BookingMode\",");
        sql.AppendLine("  d.\"CuisineTags\",");
        sql.AppendLine("  d.\"DietaryTags\"");
    }

    private static void AppendFromAndBaseFilters(
        StringBuilder sql,
        List<NpgsqlParameter> parameters,
        DateTime nowUtc)
    {
        var now = AddParam(parameters, "nowUtc", NpgsqlDbType.TimestampTz, nowUtc);
        var statuses = AddParam(parameters, "statuses", NpgsqlDbType.Array | NpgsqlDbType.Text, DiscoverableStatuses);

        sql.AppendLine("FROM \"Dinners\" AS d");
        sql.AppendLine("LEFT JOIN (");
        sql.AppendLine("  SELECT \"DinnerId\", SUM(\"Slots\")::int AS \"ReservedSlots\"");
        sql.AppendLine("  FROM \"DinnerSeatAllocations\"");
        sql.AppendLine("  WHERE \"Status\" = 'RESERVED'");
        sql.AppendLine("  GROUP BY \"DinnerId\"");
        sql.AppendLine(") AS res ON res.\"DinnerId\" = d.\"Id\"");
        sql.AppendLine("WHERE d.\"Status\" = ANY (" + statuses + ")");
        sql.AppendLine($"  AND d.\"ScheduleStartAtUtc\" IS NOT NULL AND d.\"ScheduleStartAtUtc\" > {now}");
        sql.AppendLine($"  AND d.\"ScheduleBookingClosesAtUtc\" IS NOT NULL AND d.\"ScheduleBookingClosesAtUtc\" > {now}");
        sql.AppendLine("  AND d.\"VenuePublicAreaLocality\" IS NOT NULL");
        sql.AppendLine("  AND d.\"VenuePublicAreaApproximateLatitude\" IS NOT NULL");
        sql.AppendLine("  AND d.\"VenuePublicAreaApproximateLongitude\" IS NOT NULL");
        sql.AppendLine("  AND d.\"VenuePublicAreaRadiusMeters\" IS NOT NULL");
        sql.AppendLine("  AND d.\"PricingAmount\" IS NOT NULL");
        sql.AppendLine("  AND d.\"PricingCurrency\" IS NOT NULL");
        sql.AppendLine("  AND d.\"CapacityTotalSlots\" IS NOT NULL");
        sql.AppendLine("  AND d.\"BookingPolicyMode\" IS NOT NULL");
    }

    private static void AppendBoundingBoxFilter(
        StringBuilder sql,
        List<NpgsqlParameter> parameters,
        double radiusKm,
        double originLatitude,
        double originLongitude)
    {
        // Cheap btree-index-friendly prefilter; exact Haversine radius is applied in outer query.
        var latDelta = radiusKm / 110.574;
        var cosLat = Math.Cos(originLatitude * (Math.PI / 180d));
        var lngDelta = Math.Abs(cosLat) < 0.000001 ? 180d : radiusKm / (111.320 * cosLat);

        var minLat = AddParam(parameters, "minLat", NpgsqlDbType.Double, Math.Max(-90d, originLatitude - latDelta));
        var maxLat = AddParam(parameters, "maxLat", NpgsqlDbType.Double, Math.Min(90d, originLatitude + latDelta));
        var rawMinLng = originLongitude - lngDelta;
        var rawMaxLng = originLongitude + lngDelta;

        sql.AppendLine($"  AND d.\"VenuePublicAreaApproximateLatitude\" BETWEEN {minLat} AND {maxLat}");
        if (rawMinLng < -180d)
        {
            var startLng = AddParam(parameters, "minLng", NpgsqlDbType.Double, rawMinLng + 360d);
            var endLng = AddParam(parameters, "maxLng", NpgsqlDbType.Double, rawMaxLng);
            sql.AppendLine($"  AND (d.\"VenuePublicAreaApproximateLongitude\" >= {startLng} OR d.\"VenuePublicAreaApproximateLongitude\" <= {endLng})");
        }
        else if (rawMaxLng > 180d)
        {
            var startLng = AddParam(parameters, "minLng", NpgsqlDbType.Double, rawMinLng);
            var endLng = AddParam(parameters, "maxLng", NpgsqlDbType.Double, rawMaxLng - 360d);
            sql.AppendLine($"  AND (d.\"VenuePublicAreaApproximateLongitude\" >= {startLng} OR d.\"VenuePublicAreaApproximateLongitude\" <= {endLng})");
        }
        else
        {
            var minLng = AddParam(parameters, "minLng", NpgsqlDbType.Double, rawMinLng);
            var maxLng = AddParam(parameters, "maxLng", NpgsqlDbType.Double, rawMaxLng);
            sql.AppendLine($"  AND d.\"VenuePublicAreaApproximateLongitude\" BETWEEN {minLng} AND {maxLng}");
        }
    }

    private static void AppendOptionalFilters(
        StringBuilder sql,
        List<NpgsqlParameter> parameters,
        DinnerSearchCriteria criteria)
    {
        if (criteria.FromUtc.HasValue)
        {
            var from = AddParam(parameters, "fromUtc", NpgsqlDbType.TimestampTz, EnsureUtc(criteria.FromUtc.Value));
            sql.AppendLine($"  AND d.\"ScheduleStartAtUtc\" >= {from}");
        }

        if (criteria.ToUtc.HasValue)
        {
            var to = AddParam(parameters, "toUtc", NpgsqlDbType.TimestampTz, EnsureUtc(criteria.ToUtc.Value));
            sql.AppendLine($"  AND d.\"ScheduleStartAtUtc\" <= {to}");
        }

        if (criteria.RequiredSlots.HasValue)
        {
            var slots = AddParam(parameters, "requiredSlots", NpgsqlDbType.Integer, criteria.RequiredSlots.Value);
            sql.AppendLine($"  AND (d.\"CapacityTotalSlots\" - COALESCE(res.\"ReservedSlots\", 0)) >= {slots}");
        }

        if (criteria.MaxPriceMinorUnits.HasValue)
        {
            var maxPrice = AddParam(parameters, "maxPrice", NpgsqlDbType.Integer, criteria.MaxPriceMinorUnits.Value);
            sql.AppendLine($"  AND CAST(d.\"PricingAmount\" AS integer) <= {maxPrice}");
        }

        if (!string.IsNullOrWhiteSpace(criteria.BookingMode))
        {
            var mode = AddParam(parameters, "bookingMode", NpgsqlDbType.Text, criteria.BookingMode);
            sql.AppendLine($"  AND d.\"BookingPolicyMode\" = {mode}");
        }

        if (criteria.DietaryTags.Count > 0)
        {
            var dietary = AddParam(parameters, "dietaryTags", NpgsqlDbType.Array | NpgsqlDbType.Text, criteria.DietaryTags.ToArray());
            sql.AppendLine($"  AND d.\"DietaryTags\" @> {dietary}");
        }

        if (criteria.CuisineTags.Count > 0)
        {
            var cuisines = AddParam(parameters, "cuisineTags", NpgsqlDbType.Array | NpgsqlDbType.Text, criteria.CuisineTags.ToArray());
            sql.AppendLine($"  AND d.\"CuisineTags\" && {cuisines}");
        }
    }

    private static void AppendCursorFilter(
        StringBuilder sql,
        List<NpgsqlParameter> parameters,
        DinnerSearchCriteria criteria)
    {
        var cursor = criteria.Cursor;
        if (cursor is null)
        {
            return;
        }

        var dinnerId = AddParam(parameters, "cursorDinnerId", NpgsqlDbType.Uuid, cursor.DinnerId);

        switch (criteria.Sort)
        {
            case DinnerSearchSort.Nearest:
            {
                var distance = AddParam(parameters, "cursorDistance", NpgsqlDbType.Double, cursor.DistanceMeters!.Value);
                var start = AddParam(parameters, "cursorStart", NpgsqlDbType.TimestampTz, EnsureUtc(cursor.StartAtUtc!.Value));
                sql.AppendLine($"  AND (\"DistanceMeters\" > {distance}");
                sql.AppendLine($"    OR (\"DistanceMeters\" = {distance} AND \"StartAtUtc\" > {start})");
                sql.AppendLine($"    OR (\"DistanceMeters\" = {distance} AND \"StartAtUtc\" = {start} AND \"DinnerId\"::text > ({dinnerId})::text))");
                break;
            }

            case DinnerSearchSort.Price:
            {
                var price = AddParam(parameters, "cursorPrice", NpgsqlDbType.Integer, cursor.PriceMinorUnits!.Value);
                var start = AddParam(parameters, "cursorStart", NpgsqlDbType.TimestampTz, EnsureUtc(cursor.StartAtUtc!.Value));
                sql.AppendLine($"  AND (\"PriceMinorUnits\" > {price}");
                sql.AppendLine($"    OR (\"PriceMinorUnits\" = {price} AND \"StartAtUtc\" > {start})");
                sql.AppendLine($"    OR (\"PriceMinorUnits\" = {price} AND \"StartAtUtc\" = {start} AND \"DinnerId\"::text > ({dinnerId})::text))");
                break;
            }

            default:
            {
                var start = AddParam(parameters, "cursorStart", NpgsqlDbType.TimestampTz, EnsureUtc(cursor.StartAtUtc!.Value));
                sql.AppendLine($"  AND (\"StartAtUtc\" > {start}");
                sql.AppendLine($"    OR (\"StartAtUtc\" = {start} AND \"DinnerId\"::text > ({dinnerId})::text))");
                break;
            }
        }
    }

    private static void AppendOrderBy(StringBuilder sql, DinnerSearchSort sort, bool hasOrigin)
    {
        sql.AppendLine(sort switch
        {
            DinnerSearchSort.Nearest when hasOrigin =>
                "ORDER BY \"DistanceMeters\" ASC, \"StartAtUtc\" ASC, \"DinnerId\"::text ASC",
            DinnerSearchSort.Nearest =>
                "ORDER BY \"StartAtUtc\" ASC, \"DinnerId\"::text ASC",
            DinnerSearchSort.Price =>
                "ORDER BY \"PriceMinorUnits\" ASC, \"StartAtUtc\" ASC, \"DinnerId\"::text ASC",
            _ => "ORDER BY \"StartAtUtc\" ASC, \"DinnerId\"::text ASC"
        });
    }

    private static void AppendLimit(StringBuilder sql, List<NpgsqlParameter> parameters, int limit)
    {
        var limitParam = AddParam(parameters, "limit", NpgsqlDbType.Integer, limit + 1);
        sql.AppendLine($"LIMIT {limitParam}");
    }

    private static DinnerSearchCursor BuildNextCursor(DinnerSearchSort sort, DinnerSearchRow row) =>
        new(
            sort,
            row.StartAtUtc,
            sort == DinnerSearchSort.Nearest ? row.DistanceMeters : null,
            sort == DinnerSearchSort.Price ? row.PriceMinorUnits : null,
            row.DinnerId);

    private static string AddParam(List<NpgsqlParameter> parameters, string name, NpgsqlDbType type, object value)
    {
        parameters.Add(new NpgsqlParameter(name, type) { Value = value });
        return "@" + name;
    }

    private static DateTime EnsureUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    /// <summary>
    /// Flat SQL projection row. Kept private to the repository so the DB shape does not leak.
    /// </summary>
    private sealed class DinnerSearchRow
    {
        public Guid DinnerId { get; init; }
        public string Title { get; init; } = string.Empty;
        public double DistanceMeters { get; init; }
        public string PublicAreaLocality { get; init; } = string.Empty;
        public double PublicAreaLatitude { get; init; }
        public double PublicAreaLongitude { get; init; }
        public int PublicAreaRadiusMeters { get; init; }
        public DateTime StartAtUtc { get; init; }
        public string TimeZone { get; init; } = string.Empty;
        public int PriceMinorUnits { get; init; }
        public string PriceCurrency { get; init; } = string.Empty;
        public int AvailableSlots { get; init; }
        public string BookingMode { get; init; } = string.Empty;
        public string[] CuisineTags { get; init; } = [];
        public string[] DietaryTags { get; init; } = [];

        public DinnerSearchProjection ToProjection() => new(
            DinnerId,
            Title,
            DistanceMeters,
            PublicAreaLocality,
            PublicAreaLatitude,
            PublicAreaLongitude,
            PublicAreaRadiusMeters,
            DateTime.SpecifyKind(StartAtUtc, DateTimeKind.Utc),
            TimeZone,
            PriceMinorUnits,
            PriceCurrency,
            AvailableSlots,
            BookingMode,
            CuisineTags ?? [],
            DietaryTags ?? []);
    }
}
