using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.GrantAdminRole;

public record GrantAdminRoleCommand(
    Guid ActorUserId,
    Guid UserId,
    string? Reason) : IRequest<ErrorOr<UserAccount>>;
