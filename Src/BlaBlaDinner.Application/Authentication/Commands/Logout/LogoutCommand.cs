using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Authentication.Commands.Logout;

public record LogoutCommand(UserId UserId, string RefreshToken, bool All)
    : IRequest<ErrorOr<LogoutResult>>;
