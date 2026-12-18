using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Profiles.Queries.GetHostProfile;

public class GetHostProfileQueryHandler(IHostProfileRepository profileRepository)
    : IRequestHandler<GetHostProfileQuery, ErrorOr<HostProfile>>
{
    private readonly IHostProfileRepository _profileRepository = profileRepository;

    public async Task<ErrorOr<HostProfile>> Handle(
        GetHostProfileQuery query,
        CancellationToken cancellationToken)
    {
        var hostId = HostId.Create(query.UserId.Value);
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
