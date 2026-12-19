using ErrorOr;
using MediatR;
using DinnerAggregate = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner;

namespace BlaBlaDinner.Application.Discovery.Queries.GetDinnerDetails;

public record GetDinnerDetailsQuery(Guid DinnerId) : IRequest<ErrorOr<DinnerAggregate>>;
