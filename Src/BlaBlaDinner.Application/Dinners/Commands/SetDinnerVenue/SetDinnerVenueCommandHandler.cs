using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Dinners.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Dinners.Commands.SetDinnerVenue;

public class SetDinnerVenueCommandHandler(
    IDinnerRepository dinnerRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<SetDinnerVenueCommand, ErrorOr<Dinner>>
{
    public async Task<ErrorOr<Dinner>> Handle(SetDinnerVenueCommand request, CancellationToken cancellationToken)
    {
        var dinnerId = DinnerId.Create(request.DinnerId);
        if (dinnerId.IsError) return dinnerId.Errors;
        var dinner = await dinnerRepository.FindByIdAsync(dinnerId.Value, cancellationToken);
        if (dinner is null) return Errors.Common.NotFound("Dinner.NotFound", "Dinner was not found.");
        var expectedVersion = dinner.Version;

        var address = DinnerParsing.ParseAddress(request.Line1, request.Line2, request.Locality, request.City, request.Region, request.PostalCode, request.CountryCode);
        if (address.IsError) return address.Errors;
        var geo = DinnerParsing.ParseGeoPoint(request.Latitude, request.Longitude);
        if (geo.IsError) return geo.Errors;

        // PublicAreaCalculator will be applied by domain SetVenue; radius comes from request or default 500.
        var radius = request.PublicAreaRadiusMeters ?? 500;
        var publicArea = PublicArea.Create(address.Value.Locality ?? address.Value.City, geo.Value, radius);
        if (publicArea.IsError) return publicArea.Errors;
        var venue = Venue.Create(address.Value, geo.Value, publicArea.Value, request.AccessNotes);

        var result = dinner.SetVenue(venue, request.ActorUserId, dateTimeProvider.UtcNow);
        if (result.IsError) return result.Errors;

        await dinnerRepository.SaveAsync(dinner, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return dinner;
    }
}
