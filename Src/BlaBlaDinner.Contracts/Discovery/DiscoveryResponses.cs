using BlaBlaDinner.Contracts.Dinners;

namespace BlaBlaDinner.Contracts.Discovery;

public record SearchDinnersResponse(
    SearchDinnersQueryResponse Query,
    List<DinnerSearchResultResponse> Results,
    PageResponse Page);

public record SearchDinnersQueryResponse(
    GeoPointResponse Point,
    double RadiusKm,
    int? RequiredSlots,
    string Sort);

public record DinnerSearchResultResponse(
    string DinnerId,
    string Title,
    double DistanceMeters,
    PublicAreaResponse PublicArea,
    DateTime StartAtUtc,
    string TimeZone,
    MoneyResponse PricePerSlot,
    int AvailableSlots,
    string BookingMode,
    List<string> CuisineTags,
    List<string> DietaryTags);

public record DinnerDetailsResponse(
    string DinnerId,
    string HostId,
    string MenuId,
    string Title,
    string Description,
    string Status,
    DateTime? StartAtUtc,
    DateTime? EndAtUtc,
    string? TimeZone,
    DateTime? BookingClosesAtUtc,
    PublicAreaResponse? PublicArea,
    DinnerCapacityResponse? Capacity,
    int AvailableSlots,
    MoneyResponse? PricePerSlot,
    int? PricingVersion,
    string? BookingMode,
    DinnerCancellationPolicyResponse? CancellationPolicy,
    IReadOnlyList<string> DietaryTags,
    IReadOnlyList<string> CuisineTags);

public record PageResponse(string? NextCursor, int Limit);
