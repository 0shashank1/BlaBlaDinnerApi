using System.Security.Claims;
using Asp.Versioning;
using BlaBlaDinner.Application.Authentication.Commands.Logout;
using BlaBlaDinner.Application.Authentication.Commands.RefreshSession;
using BlaBlaDinner.Application.Authentication.Commands.Register;
using BlaBlaDinner.Application.Authentication.Common;
using BlaBlaDinner.Application.Authentication.Queries.Login;
using BlaBlaDinner.Contracts.Authentication;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using ErrorOr;
using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlaBlaDinner.Api.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
public class AuthenticationController(ISender mediator, IMapper mapper) : ApiController
{
    private readonly ISender _mediator = mediator;
    private readonly IMapper _mapper = mapper;

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var command = _mapper.Map<RegisterCommand>(request);
        ErrorOr<AuthenticationResult> registerResult = await _mediator.Send(command);

        return registerResult.Match(
            authResult => Ok(_mapper.Map<AuthenticationResponse>(authResult)),
            errors => Problem(errors));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var query = _mapper.Map<LoginQuery>(request);
        var authResult = await _mediator.Send(query);

        return authResult.Match(
            authResult => Ok(_mapper.Map<AuthenticationResponse>(authResult)),
            errors => Problem(errors));
    }

    [HttpPost("refresh")]
    [Authorize]
    public async Task<IActionResult> Refresh(RefreshTokenRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = _mapper.Map<RefreshSessionCommand>((request, userId));
        var authResult = await _mediator.Send(command);

        return authResult.Match(
            authResult => Ok(_mapper.Map<AuthenticationResponse>(authResult)),
            errors => Problem(errors));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(LogoutRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = _mapper.Map<LogoutCommand>((request, userId));
        var logoutResult = await _mediator.Send(command);

        return logoutResult.Match(
            result => Ok(_mapper.Map<LogoutResponse>(result)),
            errors => Problem(errors));
    }

    private bool TryGetUserId(out UserId userId)
    {
        var value = User.FindFirstValue("sub") ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(value, out var id) && id != Guid.Empty)
        {
            userId = UserId.Rehydrate(id);
            return true;
        }

        userId = null!;
        return false;
    }
}
