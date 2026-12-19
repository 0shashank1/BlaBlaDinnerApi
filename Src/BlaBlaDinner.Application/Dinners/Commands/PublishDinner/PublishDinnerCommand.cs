using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Commands.PublishDinner;

public record PublishDinnerCommand(Guid ActorUserId, Guid DinnerId) : IRequest<ErrorOr<Dinner>>;
