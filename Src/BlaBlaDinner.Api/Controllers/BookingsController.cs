using Asp.Versioning;
using BlaBlaDinner.Application.Bookings.Commands.ApproveBooking;
using BlaBlaDinner.Application.Bookings.Commands.CancelBookingByGuest;
using BlaBlaDinner.Application.Bookings.Commands.RecordNoShow;
using BlaBlaDinner.Application.Bookings.Commands.RejectBooking;
using BlaBlaDinner.Application.Bookings.Commands.RequestBooking;
using BlaBlaDinner.Application.Bookings.Queries.GetBooking;
using BlaBlaDinner.Application.Bookings.Queries.GetBookingQuote;
using BlaBlaDinner.Application.Bookings.Queries.ListMyBookings;
using BlaBlaDinner.Contracts.Bookings;
using BlaBlaDinner.Domain.Common.Errors;
using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlaBlaDinner.Api.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
[Authorize]
public class BookingsController(ISender mediator, IMapper mapper) : ApiController
{
    private readonly ISender _mediator = mediator;
    private readonly IMapper _mapper = mapper;

    [AllowAnonymous]
    [HttpPost("dinners/{id:guid}/quotes")]
    public async Task<IActionResult> Quote(Guid id, QuoteRequest request)
    {
        var result = await _mediator.Send(new GetBookingQuoteQuery(id, request.Slots));
        return result.Match(
            value => Ok(_mapper.Map<QuoteResponse>(value)),
            errors => Problem(errors));
    }

    [HttpPost("bookings")]
    public async Task<IActionResult> RequestBooking(RequestBookingRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = new RequestBookingCommand(
            userId.Value,
            request.DinnerId,
            request.Slots,
            request.QuotedPricingVersion,
            request.Attendees?.Select(a => new RequestBookingAttendeeCommand(a.DisplayName, a.DietaryNote, a.IsPrimary)).ToList(),
            request.GuestNote);

        var result = await _mediator.Send(command);
        return result.Match(
            booking => Ok(_mapper.Map<BookingResponse>(booking)),
            errors => Problem(errors));
    }

    [HttpGet("me/bookings")]
    public async Task<IActionResult> ListMyBookings()
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new ListMyBookingsQuery(userId.Value));
        return result.Match(
            bookings => Ok(bookings.Select(_mapper.Map<BookingSummaryResponse>).ToList()),
            errors => Problem(errors));
    }

    [HttpGet("bookings/{id:guid}")]
    public async Task<IActionResult> GetBooking(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new GetBookingQuery(userId.Value, id));
        return result.Match(
            booking => Ok(_mapper.Map<BookingResponse>(booking)),
            errors => Problem(errors));
    }

    [HttpPost("bookings/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancelBookingRequest? request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new CancelBookingByGuestCommand(userId.Value, id, request?.Reason));
        return result.Match(
            booking => Ok(_mapper.Map<BookingResponse>(booking)),
            errors => Problem(errors));
    }

    /// <summary>Host-only decision; the aggregate verifies that the caller owns the dinner.</summary>
    [Authorize(Roles = "HOST")]
    [HttpPost("bookings/{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, HostDecisionRequest? request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(
            new ApproveBookingCommand(userId.Value, id, request?.Reason));
        return result.Match(
            booking => Ok(_mapper.Map<BookingResponse>(booking)),
            errors => Problem(errors));
    }

    [Authorize(Roles = "HOST")]
    [HttpPost("bookings/{id:guid}/reject")]
    public async Task<IActionResult> Reject(Guid id, HostDecisionRequest? request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(
            new RejectBookingCommand(userId.Value, id, request?.Reason));
        return result.Match(
            booking => Ok(_mapper.Map<BookingResponse>(booking)),
            errors => Problem(errors));
    }

    [Authorize(Roles = "HOST")]
    [HttpPost("bookings/{id:guid}/no-show")]
    public async Task<IActionResult> RecordNoShow(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new RecordNoShowCommand(userId.Value, id));
        return result.Match(
            booking => Ok(_mapper.Map<BookingResponse>(booking)),
            errors => Problem(errors));
    }
}
