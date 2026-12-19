using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Dinners.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerPolicies;

public class SetDinnerPoliciesCommandHandler(
    IDinnerRepository dinnerRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<SetDinnerPoliciesCommand, ErrorOr<Dinner>>
{
    public async Task<ErrorOr<Dinner>> Handle(SetDinnerPoliciesCommand request, CancellationToken cancellationToken)
    {
        var dinnerId = DinnerId.Create(request.DinnerId);
        if (dinnerId.IsError) return dinnerId.Errors;
        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null) return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");
        var expectedVersion = dinner.Version;

        var mode = DinnerParsing.ParseBookingMode(request.BookingMode);
        if (mode.IsError) return mode.Errors;
        var bookingPolicy = BookingPolicy.Create(mode.Value, request.ApprovalTimeoutHours);
        if (bookingPolicy.IsError) return bookingPolicy.Errors;

        var type = DinnerParsing.ParseCancellationPolicyType(request.CancellationPolicyType);
        if (type.IsError) return type.Errors;
        var cancellationPolicy = CancellationPolicy.Create(type.Value, request.FreeCancellationHoursBeforeStart);
        if (cancellationPolicy.IsError) return cancellationPolicy.Errors;

        var dietaryTags = DinnerParsing.ParseDietaryTags(request.DietaryTags);
        if (dietaryTags.IsError) return dietaryTags.Errors;
        var cuisineTags = DinnerParsing.ParseCuisineTags(request.CuisineTags);
        if (cuisineTags.IsError) return cuisineTags.Errors;

        var result = dinner.SetPolicies(
            bookingPolicy.Value,
            cancellationPolicy.Value,
            request.HouseRules ?? [],
            dietaryTags.Value,
            cuisineTags.Value,
            request.ActorUserId,
            dateTimeProvider.UtcNow);
        if (result.IsError) return result.Errors;

        await dinnerRepository.SaveAsync(dinner, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return dinner;
    }
}
