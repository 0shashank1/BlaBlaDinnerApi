using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Authentication.Commands.RefreshSession;

public record RefreshSessionCommand(UserId UserId, string RefreshToken)
    : IRequest<ErrorOr<AuthenticationResult>>;
