using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Commands.DraftDinner;

public record DraftDinnerCommand(
    Guid ActorUserId,
    Guid MenuId,
    string Title,
    string? Description,
    DraftDinnerScheduleCommand? Schedule,
    DraftDinnerCapacityCommand? Capacity,
    DraftDinnerMoneyCommand? PricePerSlot,
    DraftDinnerBookingPolicyCommand? BookingPolicy,
    DraftDinnerCancellationPolicyCommand? CancellationPolicy) : IRequest<ErrorOr<Dinner>>;

public record DraftDinnerScheduleCommand(DateTime StartAtUtc, DateTime EndAtUtc, string TimeZone, DateTime BookingClosesAtUtc);
public record DraftDinnerCapacityCommand(int TotalSlots, int MinSlotsPerBooking, int MaxSlotsPerBooking);
public record DraftDinnerMoneyCommand(int Amount, string Currency);
public record DraftDinnerBookingPolicyCommand(string Mode, int? ApprovalTimeoutHours);
public record DraftDinnerCancellationPolicyCommand(string Type, int FreeCancellationHoursBeforeStart);
