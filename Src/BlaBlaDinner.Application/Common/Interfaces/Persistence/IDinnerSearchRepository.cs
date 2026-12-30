using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

/// <summary>
/// Read-side port for public dinner discovery. Implementations must push filtering, ordering,
/// and keyset pagination down to the data store (no full-table in-memory scans).
/// </summary>
public interface IDinnerSearchRepository
{
    Task<DinnerSearchPage> SearchPublishedAsync(
        DinnerSearchCriteria criteria,
        CancellationToken cancellationToken = default);
}

public sealed record DinnerSearchCriteria(
    double? Latitude,
    double? Longitude,
    double RadiusKm,
    DateTime? FromUtc,
    DateTime? ToUtc,
    int? RequiredSlots,
    int? MaxPriceMinorUnits,
    IReadOnlyCollection<string> DietaryTags,
    IReadOnlyCollection<string> CuisineTags,
    string? BookingMode,
    DinnerSearchSort Sort,
    int Limit,
    DinnerSearchCursor? Cursor);

public enum DinnerSearchSort
{
    Soonest,
    Nearest,
    Price
}

public sealed record DinnerSearchCursor(
    DinnerSearchSort Sort,
    DateTime? StartAtUtc,
    double? DistanceMeters,
    int? PriceMinorUnits,
    Guid DinnerId);

public sealed record DinnerSearchPage(
    IReadOnlyList<DinnerSearchProjection> Items,
    DinnerSearchCursor? NextCursor);

public sealed record DinnerSearchProjection(
    Guid DinnerId,
    string Title,
    double DistanceMeters,
    string PublicAreaLocality,
    double PublicAreaLatitude,
    double PublicAreaLongitude,
    int PublicAreaRadiusMeters,
    DateTime StartAtUtc,
    string TimeZone,
    int PriceMinorUnits,
    string PriceCurrency,
    int AvailableSlots,
    string BookingMode,
    IReadOnlyList<string> CuisineTags,
    IReadOnlyList<string> DietaryTags);
