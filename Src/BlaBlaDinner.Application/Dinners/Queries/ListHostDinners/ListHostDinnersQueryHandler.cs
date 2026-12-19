using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Queries.ListHostDinners;

public class ListHostDinnersQueryHandler(IDinnerRepository dinnerRepository)
    : IRequestHandler<ListHostDinnersQuery, ErrorOr<IReadOnlyList<Dinner>>>
{
    public async Task<ErrorOr<IReadOnlyList<Dinner>>> Handle(ListHostDinnersQuery request, CancellationToken cancellationToken)
    {
        var hostId = HostId.Create(request.ActorUserId);
        if (hostId.IsError) return hostId.Errors;

        var dinners = await dinnerRepository.ListByHostAsync(hostId.Value, cancellationToken);
        return dinners.OrderByDescending(d => d.UpdatedAtUtc).ToList();
    }
}
