namespace BlaBlaDinner.Contracts.Dinners;

public record DinnerResponse(
    string Id,
    string HostId,
    string MenuId,
    string? Title,
    string? Description,
    string Status,
    DinnerScheduleResponse? Schedule,
    DinnerVenueResponse? Venue,
    DinnerCapacityResponse? Capacity,
    MoneyResponse? PricePerSlot,
    int? PricingVersion,
    DinnerBookingPolicyResponse? BookingPolicy,
    DinnerCancellationPolicyResponse? CancellationPolicy,
    IReadOnlyList<string> HouseRules,
    IReadOnlyList<string> DietaryTags,
    IReadOnlyList<string> CuisineTags,
    int ReservedSlots,
    int AvailableSlots,
    int Version,
    DateTime CreatedAtUtc,
    DateTime? PublishedAtUtc,
    DateTime UpdatedAtUtc);

public record DinnerScheduleResponse(
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    string TimeZone,
    DateTime BookingClosesAtUtc);

public record DinnerVenueResponse(
    AddressResponse Address,
    GeoPointResponse GeoPoint,
    PublicAreaResponse PublicArea,
    string? AccessNotes);

public record AddressResponse(
    string Line1,
    string? Line2,
    string? Locality,
    string City,
    string? Region,
    string? PostalCode,
    string CountryCode);

public record GeoPointResponse(double Latitude, double Longitude);

public record PublicAreaResponse(
    string Locality,
    GeoPointResponse ApproximatePoint,
    int RadiusMeters);

public record DinnerCapacityResponse(
    int TotalSlots,
    int MinSlotsPerBooking,
    int MaxSlotsPerBooking);

public record MoneyResponse(int Amount, string Currency);

public record DinnerBookingPolicyResponse(string Mode, int ApprovalTimeoutHours);

public record DinnerCancellationPolicyResponse(string Type, int FreeCancellationHoursBeforeStart);

public record HostDinnerSummaryResponse(
    string Id,
    string Title,
    string Status,
    DateTime? StartAtUtc,
    int? TotalSlots,
    int ReservedSlots,
    int AvailableSlots,
    int? PricingVersion,
    int Version);
