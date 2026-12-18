using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Profiles.Queries.GetHostPublicProfile;

public class GetHostPublicProfileQueryHandler(IHostProfileRepository profileRepository)
    : IRequestHandler<GetHostPublicProfileQuery, ErrorOr<HostProfile>>
{
    private readonly IHostProfileRepository _profileRepository = profileRepository;

    public async Task<ErrorOr<HostProfile>> Handle(
        GetHostPublicProfileQuery query,
        CancellationToken cancellationToken)
    {
        var hostId = HostId.Create(query.HostId);
        if (hostId.IsError)
        {
            return hostId.Errors;
        }

        var profile = await _profileRepository.FindByIdAsync(hostId.Value, cancellationToken);
        return profile is null
            ? Errors.Profile.NotFound("Host profile")
            : profile;
    }
}
