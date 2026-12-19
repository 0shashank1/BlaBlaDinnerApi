using Asp.Versioning;
using BlaBlaDinner.Application.Reviews.Commands.EditReview;
using BlaBlaDinner.Application.Reviews.Commands.ReplyToReview;
using BlaBlaDinner.Application.Reviews.Commands.ReportReview;
using BlaBlaDinner.Application.Reviews.Commands.SubmitReview;
using BlaBlaDinner.Application.Reviews.Common;
using BlaBlaDinner.Application.Reviews.Queries.ListMyReviewOpportunities;
using BlaBlaDinner.Application.Reviews.Queries.ListReviews;
using BlaBlaDinner.Contracts.Reviews;
using BlaBlaDinner.Domain.Common.Errors;
using MapsterMapper;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlaBlaDinner.Api.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
[Authorize]
public class ReviewsController(ISender mediator, IMapper mapper) : ApiController
{
    private readonly ISender _mediator = mediator;
    private readonly IMapper _mapper = mapper;

    [HttpGet("me/review-opportunities")]
    public async Task<IActionResult> ListMyReviewOpportunities()
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new ListMyReviewOpportunitiesQuery(userId.Value));
        return result.Match(
            opportunities => Ok(new ReviewOpportunityListResponse(
                opportunities.Select(_mapper.Map<ReviewOpportunityResponse>).ToList())),
            errors => Problem(errors));
    }

    [HttpPost("reviews")]
    public async Task<IActionResult> Submit(SubmitReviewRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = new SubmitReviewCommand(
            userId.Value,
            request.BookingId,
            request.SlotId,
            request.Subject.Type,
            request.Subject.Id,
            request.Overall,
            request.Criteria?.Select(c => new ReviewCriterionData(c.Criterion, c.Score)).ToList(),
            request.Title,
            request.Body);

        var result = await _mediator.Send(command);
        return result.Match(
            review => Ok(_mapper.Map<ReviewResponse>(review)),
            errors => Problem(errors));
    }

    [HttpPut("reviews/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, EditReviewRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var command = new EditReviewCommand(
            userId.Value,
            id,
            request.Overall,
            request.Criteria?.Select(c => new ReviewCriterionData(c.Criterion, c.Score)).ToList(),
            request.Title,
            request.Body);

        var result = await _mediator.Send(command);
        return result.Match(
            review => Ok(_mapper.Map<ReviewResponse>(review)),
            errors => Problem(errors));
    }

    [HttpPost("reviews/{id:guid}/reply")]
    public async Task<IActionResult> Reply(Guid id, ReplyToReviewRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new ReplyToReviewCommand(userId.Value, id, request.Body));
        return result.Match(
            review => Ok(_mapper.Map<ReviewResponse>(review)),
            errors => Problem(errors));
    }

    [HttpPost("reviews/{id:guid}/report")]
    public async Task<IActionResult> Report(Guid id, ReportReviewRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new ReportReviewCommand(userId.Value, id, request.Reason));
        return result.Match(
            review => Ok(new ReviewReportResponse(review.Id.Value, true)),
            errors => Problem(errors));
    }

    [AllowAnonymous]
    [HttpGet("reviews")]
    public async Task<IActionResult> List(
        [FromQuery] string? subjectType,
        [FromQuery] Guid? subjectId,
        [FromQuery] string? status,
        [FromQuery] int? limit,
        [FromQuery] string? cursor)
    {
        // Hidden reviews are moderation-only: anonymous or non-admin callers cannot see them.
        if (string.Equals(status, "HIDDEN", StringComparison.OrdinalIgnoreCase) &&
            !(User?.Identity?.IsAuthenticated == true && User.IsInRole("ADMIN")))
        {
            return Problem([Errors.Common.Forbidden(
                "Review.HiddenForbidden", "Only administrators may list hidden reviews.")]);
        }

        var result = await _mediator.Send(new ListReviewsQuery(
            subjectType ?? string.Empty, subjectId ?? Guid.Empty, status, limit, cursor));
        return result.Match(
            page => Ok(_mapper.Map<ReviewListResponse>(page)),
            errors => Problem(errors));
    }
}
