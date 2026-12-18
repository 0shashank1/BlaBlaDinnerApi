using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Profiles.Queries.GetHostPublicProfile;

/// <summary>Public read model for a host; the id is the host's user id.</summary>
public record GetHostPublicProfileQuery(Guid HostId) : IRequest<ErrorOr<HostProfile>>;
