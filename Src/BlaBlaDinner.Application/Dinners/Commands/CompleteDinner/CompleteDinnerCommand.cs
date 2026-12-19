using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Commands.CompleteDinner;

public record CompleteDinnerCommand(Guid ActorUserId, Guid DinnerId)
    : IRequest<ErrorOr<Dinner>>;
