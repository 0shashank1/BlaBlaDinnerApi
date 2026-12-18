using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Profiles.Queries.GetHostProfile;

public record GetHostProfileQuery(UserId UserId) : IRequest<ErrorOr<HostProfile>>;
