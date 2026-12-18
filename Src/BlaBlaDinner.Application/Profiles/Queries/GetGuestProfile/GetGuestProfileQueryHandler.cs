using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Profiles.Queries.GetGuestProfile;

public class GetGuestProfileQueryHandler(IGuestProfileRepository profileRepository)
    : IRequestHandler<GetGuestProfileQuery, ErrorOr<GuestProfile>>
{
    private readonly IGuestProfileRepository _profileRepository = profileRepository;

    public async Task<ErrorOr<GuestProfile>> Handle(
        GetGuestProfileQuery query,
        CancellationToken cancellationToken)
    {
        var guestId = GuestId.Create(query.UserId.Value);
        if (guestId.IsError)
        {
            return guestId.Errors;
        }

        var profile = await _profileRepository.FindByIdAsync(guestId.Value, cancellationToken);
        return profile is null
            ? Errors.Profile.NotFound("Guest profile")
            : profile;
    }
}
