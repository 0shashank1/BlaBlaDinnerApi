namespace BlaBlaDinner.Contracts.Bookings;

public record QuoteRequest(int Slots);

public record RequestBookingRequest(
    Guid DinnerId,
    int Slots,
    int QuotedPricingVersion,
    List<AttendeeRequest>? Attendees,
    string? GuestNote);

public record AttendeeRequest(string DisplayName, string? DietaryNote, bool IsPrimary);

public record CancelBookingRequest(string? Reason);

/// <summary>Optional host note attached to an approval or rejection decision.</summary>
public record HostDecisionRequest(string? Reason);
