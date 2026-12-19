using Asp.Versioning;
using BlaBlaDinner.Application.Dinners.Commands.CompleteDinner;
using BlaBlaDinner.Application.Dinners.Commands.DraftDinner;
using BlaBlaDinner.Application.Dinners.Commands.PublishDinner;
using BlaBlaDinner.Application.Dinners.Commands.SetDinnerCapacityAndPrice;
using BlaBlaDinner.Application.Dinners.Commands.SetDinnerPolicies;
using BlaBlaDinner.Application.Dinners.Commands.SetDinnerSchedule;
using BlaBlaDinner.Application.Dinners.Commands.SetDinnerVenue;
using BlaBlaDinner.Application.Dinners.Queries.ListDinnerBookings;
using BlaBlaDinner.Application.Dinners.Queries.ListHostDinners;
using BlaBlaDinner.Contracts.Bookings;
using BlaBlaDinner.Contracts.Dinners;
using BlaBlaDinner.Domain.Common.Errors;
using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlaBlaDinner.Api.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
[Authorize(Roles = "HOST")]
public class DinnersController(ISender mediator, IMapper mapper) : ApiController
{
    private readonly ISender _mediator = mediator;
    private readonly IMapper _mapper = mapper;

    [HttpPost("dinners")]
    public async Task<IActionResult> DraftDinner(DraftDinnerRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = _mapper.Map<DraftDinnerCommand>(request) with { ActorUserId = userId.Value };
        var result = await _mediator.Send(command);
        return result.Match(
            dinner => Ok(_mapper.Map<DinnerResponse>(dinner)),
            errors => Problem(errors));
    }

    [HttpPut("dinners/{id:guid}/venue")]
    public async Task<IActionResult> SetVenue(Guid id, SetDinnerVenueRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = new SetDinnerVenueCommand(
            userId.Value,
            id,
            request.Address.Line1,
            request.Address.Line2,
            request.Address.Locality,
            request.Address.City,
            request.Address.Region,
            request.Address.PostalCode,
            request.Address.CountryCode,
            request.GeoPoint.Latitude,
            request.GeoPoint.Longitude,
            request.PublicAreaRadiusMeters,
            request.AccessNotes);

        var result = await _mediator.Send(command);
        return result.Match(
            dinner => Ok(_mapper.Map<DinnerResponse>(dinner)),
            errors => Problem(errors));
    }

    [HttpPut("dinners/{id:guid}/schedule")]
    public async Task<IActionResult> SetSchedule(Guid id, SetDinnerScheduleRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = new SetDinnerScheduleCommand(
            userId.Value,
            id,
            request.StartAtUtc,
            request.EndAtUtc,
            request.TimeZone,
            request.BookingClosesAtUtc);

        var result = await _mediator.Send(command);
        return result.Match(
            dinner => Ok(_mapper.Map<DinnerResponse>(dinner)),
            errors => Problem(errors));
    }

    [HttpPut("dinners/{id:guid}/capacity-price")]
    public async Task<IActionResult> SetCapacityAndPrice(Guid id, SetDinnerCapacityAndPriceRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = new SetDinnerCapacityAndPriceCommand(
            userId.Value,
            id,
            request.TotalSlots,
            request.MinSlotsPerBooking,
            request.MaxSlotsPerBooking,
            request.PricePerSlot.Amount,
            request.PricePerSlot.Currency);

        var result = await _mediator.Send(command);
        return result.Match(
            dinner => Ok(_mapper.Map<DinnerResponse>(dinner)),
            errors => Problem(errors));
    }

    [HttpPut("dinners/{id:guid}/policies")]
    public async Task<IActionResult> SetPolicies(Guid id, SetDinnerPoliciesRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = new SetDinnerPoliciesCommand(
            userId.Value,
            id,
            request.BookingPolicy.Mode,
            request.BookingPolicy.ApprovalTimeoutHours,
            request.CancellationPolicy.Type,
            request.CancellationPolicy.FreeCancellationHoursBeforeStart,
            request.HouseRules,
            request.DietaryTags,
            request.CuisineTags);

        var result = await _mediator.Send(command);
        return result.Match(
            dinner => Ok(_mapper.Map<DinnerResponse>(dinner)),
            errors => Problem(errors));
    }

    [HttpPost("dinners/{id:guid}/publish")]
    public async Task<IActionResult> Publish(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new PublishDinnerCommand(userId.Value, id));
        return result.Match(
            dinner => Ok(_mapper.Map<DinnerResponse>(dinner)),
            errors => Problem(errors));
    }

    [HttpPost("dinners/{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new CompleteDinnerCommand(userId.Value, id));
        return result.Match(
            dinner => Ok(_mapper.Map<DinnerResponse>(dinner)),
            errors => Problem(errors));
    }

    [HttpGet("dinners/{id:guid}/bookings")]
    public async Task<IActionResult> ListBookings(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new ListDinnerBookingsQuery(userId.Value, id));
        return result.Match(
            bookings => Ok(bookings.Select(_mapper.Map<BookingResponse>).ToList()),
            errors => Problem(errors));
    }

    [HttpGet("host/dinners")]
    public async Task<IActionResult> ListHostDinners()
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new ListHostDinnersQuery(userId.Value));
        return result.Match(
            dinners => Ok(dinners.Select(_mapper.Map<HostDinnerSummaryResponse>).ToList()),
            errors => Problem(errors));
    }
}
