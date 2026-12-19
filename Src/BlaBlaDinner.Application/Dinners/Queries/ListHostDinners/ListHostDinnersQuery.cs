using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Queries.ListHostDinners;

public record ListHostDinnersQuery(Guid ActorUserId) : IRequest<ErrorOr<IReadOnlyList<Dinner>>>;
