namespace BlaBlaDinner.Contracts.Dinners;

public record DraftDinnerRequest(
    Guid MenuId,
    string Title,
    string? Description,
    DinnerScheduleRequest? Schedule,
    DinnerCapacityRequest? Capacity,
    MoneyRequest? PricePerSlot,
    DinnerBookingPolicyRequest? BookingPolicy,
    DinnerCancellationPolicyRequest? CancellationPolicy);

public record SetDinnerVenueRequest(
    AddressRequest Address,
    GeoPointRequest GeoPoint,
    int? PublicAreaRadiusMeters,
    string? AccessNotes);

public record SetDinnerScheduleRequest(
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    string TimeZone,
    DateTime BookingClosesAtUtc);

public record SetDinnerCapacityAndPriceRequest(
    int TotalSlots,
    int MinSlotsPerBooking,
    int MaxSlotsPerBooking,
    MoneyRequest PricePerSlot);

public record SetDinnerPoliciesRequest(
    DinnerBookingPolicyRequest BookingPolicy,
    DinnerCancellationPolicyRequest CancellationPolicy,
    List<string>? HouseRules,
    List<string>? DietaryTags,
    List<string>? CuisineTags);

public record DinnerScheduleRequest(
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    string TimeZone,
    DateTime BookingClosesAtUtc);

public record DinnerCapacityRequest(
    int TotalSlots,
    int MinSlotsPerBooking,
    int MaxSlotsPerBooking);

public record DinnerBookingPolicyRequest(
    string Mode,
    int? ApprovalTimeoutHours);

public record DinnerCancellationPolicyRequest(
    string Type,
    int FreeCancellationHoursBeforeStart);

public record AddressRequest(
    string Line1,
    string? Line2,
    string? Locality,
    string City,
    string? Region,
    string? PostalCode,
    string CountryCode);

public record GeoPointRequest(double Latitude, double Longitude);
public record MoneyRequest(int Amount, string Currency);
