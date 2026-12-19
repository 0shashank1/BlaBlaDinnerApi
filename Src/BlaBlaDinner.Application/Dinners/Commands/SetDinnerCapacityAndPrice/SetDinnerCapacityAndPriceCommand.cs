using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerCapacityAndPrice;

public record SetDinnerCapacityAndPriceCommand(
    Guid ActorUserId,
    Guid DinnerId,
    int TotalSlots,
    int MinSlotsPerBooking,
    int MaxSlotsPerBooking,
    int Amount,
    string Currency) : IRequest<ErrorOr<Dinner>>;
