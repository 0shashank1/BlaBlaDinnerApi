using ErrorOr;
using MediatR;
using BlaBlaDinner.Application.Authentication.Common;

namespace BlaBlaDinner.Application.Authentication.Commands.Register;

public record RegisterCommand(
    string FirstName,
    string LastName,
    string Email,
    string Password
): IRequest<ErrorOr<AuthenticationResult>>;
