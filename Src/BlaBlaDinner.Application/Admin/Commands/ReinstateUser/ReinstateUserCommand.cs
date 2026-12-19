using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.ReinstateUser;

public record ReinstateUserCommand(Guid ActorUserId, Guid UserId)
    : IRequest<ErrorOr<UserAccount>>;
