using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerSchedule;

public class SetDinnerScheduleCommandHandler(
    IDinnerRepository dinnerRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<SetDinnerScheduleCommand, ErrorOr<Dinner>>
{
    public async Task<ErrorOr<Dinner>> Handle(SetDinnerScheduleCommand request, CancellationToken cancellationToken)
    {
        var dinnerId = DinnerId.Create(request.DinnerId);
        if (dinnerId.IsError) return dinnerId.Errors;
        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null) return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");
        var expectedVersion = dinner.Version;

        var schedule = DinnerSchedule.Create(request.StartAtUtc, request.EndAtUtc, request.TimeZone, request.BookingClosesAtUtc);
        if (schedule.IsError) return schedule.Errors;

        var result = dinner.SetSchedule(schedule.Value, request.ActorUserId, dateTimeProvider.UtcNow);
        if (result.IsError) return result.Errors;

        await dinnerRepository.SaveAsync(dinner, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return dinner;
    }
}
