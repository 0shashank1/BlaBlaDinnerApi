using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerSchedule;

public record SetDinnerScheduleCommand(
    Guid ActorUserId,
    Guid DinnerId,
    DateTime StartAtUtc,
    DateTime EndAtUtc,
    string TimeZone,
    DateTime BookingClosesAtUtc) : IRequest<ErrorOr<Dinner>>;
