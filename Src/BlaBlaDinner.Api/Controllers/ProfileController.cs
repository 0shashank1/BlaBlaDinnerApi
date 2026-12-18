using Asp.Versioning;
using BlaBlaDinner.Application.Profiles.Commands.UpsertGuestProfile;
using BlaBlaDinner.Application.Profiles.Commands.UpsertHostProfile;
using BlaBlaDinner.Application.Profiles.Queries.GetGuestProfile;
using BlaBlaDinner.Application.Profiles.Queries.GetHostProfile;
using BlaBlaDinner.Contracts.Profiles;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using ErrorOr;
using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlaBlaDinner.Api.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/me")]
public class ProfileController(ISender mediator, IMapper mapper) : ApiController
{
    private readonly ISender _mediator = mediator;
    private readonly IMapper _mapper = mapper;

    [HttpGet("guest-profile")]
    [Authorize(Roles = "GUEST")]
    public async Task<IActionResult> GetGuestProfile()
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        ErrorOr<GuestProfile> result = await _mediator.Send(new GetGuestProfileQuery(userId));

        return result.Match(
            profile => Ok(_mapper.Map<GuestProfileResponse>(profile)),
            errors => Problem(errors));
    }

    [HttpPut("guest-profile")]
    [Authorize(Roles = "GUEST")]
    public async Task<IActionResult> UpsertGuestProfile(GuestProfileRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = _mapper.Map<UpsertGuestProfileCommand>((request, userId));
        ErrorOr<GuestProfile> result = await _mediator.Send(command);

        return result.Match(
            profile => Ok(_mapper.Map<GuestProfileResponse>(profile)),
            errors => Problem(errors));
    }

    [HttpGet("host-profile")]
    [Authorize(Roles = "HOST")]
    public async Task<IActionResult> GetHostProfile()
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        ErrorOr<HostProfile> result = await _mediator.Send(new GetHostProfileQuery(userId));

        return result.Match(
            profile => Ok(_mapper.Map<HostProfileResponse>(profile)),
            errors => Problem(errors));
    }

    [HttpPut("host-profile")]
    [Authorize(Roles = "HOST")]
    public async Task<IActionResult> UpsertHostProfile(HostProfileRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = _mapper.Map<UpsertHostProfileCommand>((request, userId));
        ErrorOr<HostProfile> result = await _mediator.Send(command);

        return result.Match(
            profile => Ok(_mapper.Map<HostProfileResponse>(profile)),
            errors => Problem(errors));
    }
}
