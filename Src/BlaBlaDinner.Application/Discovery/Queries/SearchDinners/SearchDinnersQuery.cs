using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Discovery.Queries.SearchDinners;

public record SearchDinnersQuery(
    double? Lat,
    double? Lng,
    double? RadiusKm,
    DateTime? From,
    DateTime? To,
    int? Slots,
    int? MaxPriceMinorUnits,
    List<string>? Dietary,
    List<string>? Cuisine,
    string? BookingMode,
    string? Sort,
    int? Limit,
    string? Cursor) : IRequest<ErrorOr<SearchDinnersResult>>;

public record SearchDinnersResult(
    double? Lat,
    double? Lng,
    double RadiusKm,
    int? RequiredSlots,
    string Sort,
    IReadOnlyList<DinnerSearchItem> Items,
    string? NextCursor,
    int Limit);

public record DinnerSearchItem(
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
