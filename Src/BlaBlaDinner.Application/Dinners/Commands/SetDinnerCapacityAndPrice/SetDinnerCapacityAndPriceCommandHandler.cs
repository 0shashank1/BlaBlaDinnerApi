using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Dinners.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerCapacityAndPrice;

public class SetDinnerCapacityAndPriceCommandHandler(
    IDinnerRepository dinnerRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<SetDinnerCapacityAndPriceCommand, ErrorOr<Dinner>>
{
    public async Task<ErrorOr<Dinner>> Handle(SetDinnerCapacityAndPriceCommand request, CancellationToken cancellationToken)
    {
        var dinnerId = DinnerId.Create(request.DinnerId);
        if (dinnerId.IsError) return dinnerId.Errors;
        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null) return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");
        var expectedVersion = dinner.Version;

        var capacity = Capacity.Create(request.TotalSlots, request.MinSlotsPerBooking, request.MaxSlotsPerBooking);
        if (capacity.IsError) return capacity.Errors;
        var price = DinnerParsing.ParseMoney(request.Amount, request.Currency);
        if (price.IsError) return price.Errors;

        var result = dinner.SetCapacityAndPrice(capacity.Value, price.Value, request.ActorUserId, dateTimeProvider.UtcNow);
        if (result.IsError) return result.Errors;

        await dinnerRepository.SaveAsync(dinner, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return dinner;
    }
}
