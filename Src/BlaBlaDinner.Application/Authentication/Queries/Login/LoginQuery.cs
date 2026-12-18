using ErrorOr;
using MediatR;
using BlaBlaDinner.Application.Authentication.Common;

namespace BlaBlaDinner.Application.Authentication.Queries.Login;

public record LoginQuery(
    string Email,
    string Password,
    string? Device
): IRequest<ErrorOr<AuthenticationResult>>;
