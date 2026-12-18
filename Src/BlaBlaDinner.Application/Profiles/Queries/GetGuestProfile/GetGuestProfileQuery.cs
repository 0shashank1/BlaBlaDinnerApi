using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Profiles.Queries.GetGuestProfile;

public record GetGuestProfileQuery(UserId UserId) : IRequest<ErrorOr<GuestProfile>>;
