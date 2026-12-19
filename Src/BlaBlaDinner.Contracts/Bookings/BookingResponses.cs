namespace BlaBlaDinner.Contracts.Bookings;

public record QuoteResponse(
    string DinnerId,
    int Slots,
    MoneyResponse PricePerSlot,
    int PricingVersion,
    int AvailableSlots,
    PriceBreakdownResponse Breakdown,
    DateTime ValidUntilUtc);

public record PriceBreakdownResponse(
    MoneyResponse Subtotal,
    MoneyResponse PlatformFee,
    MoneyResponse Tax,
    MoneyResponse Total,
    IReadOnlyList<BillLineResponse> Lines);

public record BillLineResponse(
    string Code,
    string Description,
    int Quantity,
    int? UnitAmount,
    decimal? Rate,
    int Amount);

public record BookingResponse(
    string Id,
    string DinnerId,
    string HostId,
    string GuestId,
    string MenuId,
    string Status,
    int Slots,
    IReadOnlyList<AttendeeResponse> Attendees,
    string? GuestNote,
    DinnerTimingResponse DinnerTiming,
    CancellationPolicyResponse CancellationPolicy,
    string BookingMode,
    ApprovalDeadlineResponse? ApprovalDeadline,
    BillResponse Bill,
    DecisionResponse? Decision,
    CancellationResponse? Cancellation,
    int Version,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public record AttendeeResponse(string Id, string DisplayName, string? DietaryNote, bool IsPrimary);
public record DinnerTimingResponse(DateTime StartAtUtc, string TimeZone);
public record CancellationPolicyResponse(string Type, int FreeCancellationHoursBeforeStart);
public record ApprovalDeadlineResponse(DateTime ExpiresAtUtc);
public record DecisionResponse(DateTime DecidedAtUtc, string DecidedBy, string? Reason);
public record CancellationResponse(DateTime CancelledAtUtc, string CancelledBy, string? Reason, bool IsLate);

public record BillResponse(
    string Id,
    string Currency,
    PriceBasisResponse PriceBasis,
    IReadOnlyList<BillLineResponse> Lines,
    MoneyResponse Subtotal,
    MoneyResponse PlatformFee,
    MoneyResponse Tax,
    MoneyResponse Total,
    string PaymentMode,
    DateTime CalculatedAtUtc);

public record PriceBasisResponse(int PricePerSlotAmount, string Currency, int PricingVersion, decimal PlatformFeeRate, decimal TaxRate);
public record MoneyResponse(int Amount, string Currency);

public record BookingSummaryResponse(
    string Id,
    string DinnerId,
    string Status,
    int Slots,
    DateTime StartAtUtc,
    MoneyResponse Total,
    int Version,
    DateTime CreatedAtUtc);
