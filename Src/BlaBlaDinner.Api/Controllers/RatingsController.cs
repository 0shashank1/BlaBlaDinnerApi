using Asp.Versioning;
using BlaBlaDinner.Application.Reviews.Queries.GetRatingSummary;
using BlaBlaDinner.Contracts.Reviews;
using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlaBlaDinner.Api.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
[AllowAnonymous]
public class RatingsController(ISender mediator, IMapper mapper) : ApiController
{
    private readonly ISender _mediator = mediator;
    private readonly IMapper _mapper = mapper;

    [HttpGet("ratings/{subjectType}/{subjectId:guid}")]
    public async Task<IActionResult> Get(string subjectType, Guid subjectId)
    {
        var result = await _mediator.Send(new GetRatingSummaryQuery(subjectType, subjectId));
        return result.Match(
            summary => Ok(_mapper.Map<RatingSummaryResponse>(summary)),
            errors => Problem(errors));
    }
}
