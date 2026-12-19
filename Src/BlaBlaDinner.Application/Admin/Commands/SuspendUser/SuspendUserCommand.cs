using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.SuspendUser;

public record SuspendUserCommand(
    Guid ActorUserId,
    Guid UserId,
    string Reason) : IRequest<ErrorOr<UserAccount>>;
