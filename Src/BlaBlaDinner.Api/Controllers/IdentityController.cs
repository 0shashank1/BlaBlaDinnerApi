using System.Security.Claims;
using Asp.Versioning;
using BlaBlaDinner.Application.Authentication.Commands.GrantHostRole;
using BlaBlaDinner.Application.Authentication.Common;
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
[Route("api/v{version:apiVersion}/me/roles")]
public class IdentityController(ISender mediator, IMapper mapper) : ApiController
{
    private readonly ISender _mediator = mediator;
    private readonly IMapper _mapper = mapper;

    [HttpPost("host")]
    [Authorize]
    public async Task<IActionResult> GrantHostRole()
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        ErrorOr<AuthenticationResult> result = await _mediator.Send(new GrantHostRoleCommand(userId));

        return result.Match(
            authResult => Ok(_mapper.Map<AuthenticationResponse>(authResult)),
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
