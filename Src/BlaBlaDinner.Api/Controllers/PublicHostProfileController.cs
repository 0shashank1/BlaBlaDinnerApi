using Asp.Versioning;
using BlaBlaDinner.Application.Profiles.Queries.GetHostPublicProfile;
using BlaBlaDinner.Contracts.Profiles;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using ErrorOr;
using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlaBlaDinner.Api.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/hosts")]
public class PublicHostProfileController(ISender mediator, IMapper mapper) : ApiController
{
    private readonly ISender _mediator = mediator;
    private readonly IMapper _mapper = mapper;

    [HttpGet("{hostId}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetHostProfile(string hostId)
    {
        if (!Guid.TryParse(hostId, out var id))
        {
            return Problem([Errors.Profile.Invalid("Host id", "Host id must be a GUID.")]);
        }

        ErrorOr<HostProfile> result = await _mediator.Send(new GetHostPublicProfileQuery(id));

        return result.Match(
            profile => Ok(_mapper.Map<HostProfileResponse>(profile)),
            errors => Problem(errors));
    }
}
