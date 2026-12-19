using Asp.Versioning;
using BlaBlaDinner.Application.Admin.Commands.GrantAdminRole;
using BlaBlaDinner.Application.Admin.Commands.HideReview;
using BlaBlaDinner.Application.Admin.Commands.ReinstateUser;
using BlaBlaDinner.Application.Admin.Commands.RestoreReview;
using BlaBlaDinner.Application.Admin.Commands.RevokeHostVerification;
using BlaBlaDinner.Application.Admin.Commands.SuspendUser;
using BlaBlaDinner.Application.Admin.Commands.VerifyHost;
using BlaBlaDinner.Contracts.Admin;
using BlaBlaDinner.Domain.Common.Errors;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BlaBlaDinner.Api.Controllers;

/// <summary>
/// Admin-only moderation routes. The policy is enforced at the transport boundary and again by
/// AdminGuard inside every handler, so the commands are safe when invoked from any transport.
/// </summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}")]
[Authorize(Roles = "ADMIN")]
public class AdminController(ISender mediator) : ApiController
{
    private readonly ISender _mediator = mediator;

    [HttpPost("admin/users/{id:guid}/suspend")]
    public async Task<IActionResult> SuspendUser(Guid id, SuspendUserRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new SuspendUserCommand(
            userId.Value, id, request.Reason));
        return result.Match(
            account => Ok(new AdminUserStatusResponse(account.Id.Value, account.Status.Name)),
            errors => Problem(errors));
    }

    [HttpPost("admin/users/{id:guid}/reinstate")]
    public async Task<IActionResult> ReinstateUser(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new ReinstateUserCommand(userId.Value, id));
        return result.Match(
            account => Ok(new AdminUserStatusResponse(account.Id.Value, account.Status.Name)),
            errors => Problem(errors));
    }

    [HttpPost("admin/users/{id:guid}/grant-admin")]
    public async Task<IActionResult> GrantAdminRole(Guid id, GrantAdminRoleRequest? request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new GrantAdminRoleCommand(
            userId.Value, id, request?.Reason));
        return result.Match(
            account => Ok(new AdminUserRolesResponse(
                account.Id.Value,
                account.Roles.Select(role => role.Name).ToList())),
            errors => Problem(errors));
    }

    [HttpPost("admin/hosts/{id:guid}/verify")]
    public async Task<IActionResult> VerifyHost(Guid id, AdminHostVerificationRequest? request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new VerifyHostCommand(
            userId.Value, id, request?.Reason));
        return result.Match(
            profile => Ok(new AdminHostVerificationResponse(
                profile.Id.Value, profile.Verification.Status.Name)),
            errors => Problem(errors));
    }

    [HttpPost("admin/hosts/{id:guid}/revoke")]
    public async Task<IActionResult> RevokeHostVerification(
        Guid id, AdminHostVerificationRequest? request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new RevokeHostVerificationCommand(
            userId.Value, id, request?.Reason));
        return result.Match(
            profile => Ok(new AdminHostVerificationResponse(
                profile.Id.Value, profile.Verification.Status.Name)),
            errors => Problem(errors));
    }

    [HttpPost("admin/reviews/{id:guid}/hide")]
    public async Task<IActionResult> HideReview(Guid id, HideReviewRequest request)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new HideReviewCommand(
            userId.Value, id, request.Reason));
        return result.Match(
            review => Ok(new AdminReviewStatusResponse(review.Id.Value, review.Status.Name)),
            errors => Problem(errors));
    }

    [HttpPost("admin/reviews/{id:guid}/restore")]
    public async Task<IActionResult> RestoreReview(Guid id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Problem([Errors.Authentication.InvalidAccessToken]);
        }

        var result = await _mediator.Send(new RestoreReviewCommand(userId.Value, id));
        return result.Match(
            review => Ok(new AdminReviewStatusResponse(review.Id.Value, review.Status.Name)),
            errors => Problem(errors));
    }
}
