using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerPolicies;

public record SetDinnerPoliciesCommand(
    Guid ActorUserId,
    Guid DinnerId,
    string BookingMode,
    int? ApprovalTimeoutHours,
    string CancellationPolicyType,
    int FreeCancellationHoursBeforeStart,
    List<string>? HouseRules,
    List<string>? DietaryTags,
    List<string>? CuisineTags) : IRequest<ErrorOr<Dinner>>;
