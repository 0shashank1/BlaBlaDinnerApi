using Asp.Versioning;
using BlaBlaDinner.Application.Discovery.Queries.GetDinnerDetails;
using BlaBlaDinner.Application.Discovery.Queries.SearchDinners;
using BlaBlaDinner.Contracts.Discovery;
using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BlaBlaDinner.Api.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
[AllowAnonymous]
public class DiscoveryController(ISender mediator, IMapper mapper) : ApiController
{
    private readonly ISender _mediator = mediator;
    private readonly IMapper _mapper = mapper;

    [HttpGet("discovery/dinners")]
    [ResponseCache(Duration = 15, VaryByQueryKeys = ["*"])]
    [EnableRateLimiting("DiscoverySearch")]
    public async Task<IActionResult> SearchDinners(
        [FromQuery] double? lat,
        [FromQuery] double? lng,
        [FromQuery] double? radiusKm,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int? slots,
        [FromQuery] int? maxPrice,
        [FromQuery] List<string>? dietary,
        [FromQuery] List<string>? cuisine,
        [FromQuery] string? bookingMode,
        [FromQuery] string? sort,
        [FromQuery] int? limit,
        [FromQuery] string? cursor)
    {
        var result = await _mediator.Send(new SearchDinnersQuery(lat, lng, radiusKm, from, to, slots, maxPrice, dietary, cuisine, bookingMode, sort, limit, cursor));
        return result.Match(
            value => Ok(_mapper.Map<SearchDinnersResponse>(value)),
            errors => Problem(errors));
    }

    [HttpGet("dinners/{id:guid}")]
    public async Task<IActionResult> GetDinner(Guid id)
    {
        var result = await _mediator.Send(new GetDinnerDetailsQuery(id));
        return result.Match(
            dinner => Ok(_mapper.Map<DinnerDetailsResponse>(dinner)),
            errors => Problem(errors));
    }
}
