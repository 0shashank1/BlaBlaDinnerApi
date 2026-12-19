using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerVenue;

public record SetDinnerVenueCommand(
    Guid ActorUserId,
    Guid DinnerId,
    string Line1,
    string? Line2,
    string? Locality,
    string City,
    string? Region,
    string? PostalCode,
    string CountryCode,
    double Latitude,
    double Longitude,
    int? PublicAreaRadiusMeters,
    string? AccessNotes) : IRequest<ErrorOr<Dinner>>;
