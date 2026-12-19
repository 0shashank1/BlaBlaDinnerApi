using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;
using MediatR;
using DinnerAggregate = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner;

namespace BlaBlaDinner.Application.Discovery.Queries.GetDinnerDetails;

public class GetDinnerDetailsQueryHandler(IDinnerRepository dinnerRepository)
    : IRequestHandler<GetDinnerDetailsQuery, ErrorOr<DinnerAggregate>>
{
    public async Task<ErrorOr<DinnerAggregate>> Handle(GetDinnerDetailsQuery request, CancellationToken cancellationToken)
    {
        var dinnerId = DinnerId.Create(request.DinnerId);
        if (dinnerId.IsError) return dinnerId.Errors;

        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null) return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");

        // Public details: only published/booking-closed dinners are discoverable (drafts are host-private).
        if (dinner.Status == DinnerStatus.Draft)
            return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");

        return dinner;
    }
}
