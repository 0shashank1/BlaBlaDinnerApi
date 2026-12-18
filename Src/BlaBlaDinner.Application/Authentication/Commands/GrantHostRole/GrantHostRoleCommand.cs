using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Authentication.Commands.GrantHostRole;

public record GrantHostRoleCommand(UserId UserId) : IRequest<ErrorOr<AuthenticationResult>>;
