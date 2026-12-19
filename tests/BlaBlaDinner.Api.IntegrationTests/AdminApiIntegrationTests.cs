using System.Net;
using BlaBlaDinner.Api.IntegrationTests.Infrastructure;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Events;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.Events;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.Events;
using BlaBlaDinner.Domain.Reviews.Shared;
using Xunit;

namespace BlaBlaDinner.Api.IntegrationTests;

/// <summary>
/// End-to-end coverage of the admin HTTP surface: real routing, versioning, authentication,
/// role policy, model binding, FluentValidation, MediatR pipeline and domain transitions.
/// Persistence ports are in-memory so the suite is deterministic and needs no database.
/// </summary>
public sealed class AdminApiIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory = factory;

    [Fact]
    public async Task AdminEndpoint_WithoutToken_Returns401()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Post($"/api/v1/admin/users/{Guid.NewGuid()}/grant-admin", new { reason = "Audit" }));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AdminEndpoint_WithoutVersionSegment_Returns404()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Post($"/api/admin/users/{Guid.NewGuid()}/grant-admin", new { reason = "Audit" }));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GrantAdminRole_ByAdmin_AddsRoleAuditsGrantAndReturns200()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var targetId = _factory.SeedUser();
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(adminId, "ADMIN");

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/users/{targetId}/grant-admin",
            new { reason = "Joining the moderation rota" },
            token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            Assert.Equal(targetId, json.RootElement.GetProperty("id").GetGuid());
            var roles = json.RootElement.GetProperty("roles")
                .EnumerateArray().Select(role => role.GetString()).ToList();
            Assert.Contains("GUEST", roles);
            Assert.Contains("ADMIN", roles);
        }

        var target = _factory.Accounts.Accounts[targetId];
        Assert.Contains(Role.Admin, target.Roles);
        var grant = Assert.Single(target.DomainEvents.OfType<AdminRoleGranted>());
        Assert.Equal(adminId, grant.GrantedByUserId);
        Assert.Equal("Joining the moderation rota", grant.Reason);
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task GrantAdminRole_RepeatedByAdmin_Returns200WithoutSecondAuditEvent()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var targetId = _factory.SeedUser();
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(adminId, "ADMIN");
        var url = $"/api/v1/admin/users/{targetId}/grant-admin";

        using var first = await client.SendAsync(
            HttpHelpers.Post(url, new { reason = "First" }, token));
        using var second = await client.SendAsync(
            HttpHelpers.Post(url, new { reason = "Repeat" }, token));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Single(_factory.Accounts.Accounts[targetId].DomainEvents.OfType<AdminRoleGranted>());
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task GrantAdminRole_ByNonAdmin_Returns403()
    {
        _factory.Reset();
        var guestId = _factory.SeedUser();
        var targetId = _factory.SeedUser();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/users/{targetId}/grant-admin",
            new { reason = "Escalate" },
            _factory.CreateToken(guestId, "GUEST")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain(Role.Admin, _factory.Accounts.Accounts[targetId].Roles);
    }

    [Fact]
    public async Task GrantAdminRole_WithStaleAdminClaim_Returns403FromPersistedRoleGuard()
    {
        _factory.Reset();
        var actorId = _factory.SeedUser(); // persisted as GUEST only
        var targetId = _factory.SeedUser();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/users/{targetId}/grant-admin",
            new { reason = "Stale token" },
            _factory.CreateToken(actorId, "ADMIN")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Admin.Forbidden"));
        Assert.DoesNotContain(Role.Admin, _factory.Accounts.Accounts[targetId].Roles);
    }

    [Fact]
    public async Task GrantAdminRole_ForUnknownUser_Returns404()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/users/{Guid.NewGuid()}/grant-admin",
            new { reason = "Unknown" },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "IAM.UserNotFound"));
    }

    [Fact]
    public async Task GrantAdminRole_ForSuspendedUser_Returns409()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var targetId = _factory.SeedUser(status: Domain.IdentityAndAccess.UserAccountAggregate.Enums.AccountStatus.Suspended);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/users/{targetId}/grant-admin",
            new { reason = "Still suspend" },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "IAM.Suspended"));
    }

    [Fact]
    public async Task GrantAdminRole_WithOverlongReason_Returns400()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var targetId = _factory.SeedUser();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/users/{targetId}/grant-admin",
            new { reason = new string('x', 501) },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => string.Equals(field, "Reason", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(Role.Admin, _factory.Accounts.Accounts[targetId].Roles);
    }

    [Fact]
    public async Task VerifyHost_ByAdmin_Returns200AndAuditsVerification()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var hostId = _factory.SeedHostProfile();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/hosts/{hostId}/verify",
            new { reason = "Documents checked" },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            Assert.Equal(hostId, json.RootElement.GetProperty("id").GetGuid());
            Assert.Equal(
                "VERIFIED", json.RootElement.GetProperty("verificationStatus").GetString());
        }

        var profile = _factory.HostProfiles.Profiles[hostId];
        Assert.Equal(VerificationStatus.Verified, profile.Verification.Status);
        var verified = Assert.Single(profile.DomainEvents.OfType<HostVerified>());
        Assert.Equal(adminId, verified.VerifiedBy);
        Assert.Equal("Documents checked", verified.Reason);
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task VerifyHost_RepeatedByAdmin_IsIdempotent()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var hostId = _factory.SeedHostProfile();
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(adminId, "ADMIN");
        var url = $"/api/v1/admin/hosts/{hostId}/verify";

        using var first = await client.SendAsync(HttpHelpers.Post(url, new { reason = "First" }, token));
        using var second = await client.SendAsync(HttpHelpers.Post(url, new { reason = "Repeat" }, token));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Single(_factory.HostProfiles.Profiles[hostId].DomainEvents.OfType<HostVerified>());
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task VerifyHost_ByNonAdmin_Returns403()
    {
        _factory.Reset();
        var guestId = _factory.SeedUser();
        var hostId = _factory.SeedHostProfile();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/hosts/{hostId}/verify",
            new { reason = "Self approval" },
            _factory.CreateToken(guestId, "GUEST")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(VerificationStatus.Unverified, _factory.HostProfiles.Profiles[hostId].Verification.Status);
    }

    [Fact]
    public async Task VerifyHost_ForMissingProfile_Returns404()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/hosts/{Guid.NewGuid()}/verify",
            new { reason = "Missing" },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Profile.NotFound"));
    }

    [Fact]
    public async Task RevokeHostVerification_ByAdmin_Returns200AndAuditsRevocation()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var hostId = _factory.SeedVerifiedHostProfile();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/hosts/{hostId}/revoke",
            new { reason = "Documents expired" },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            Assert.Equal("REVOKED", json.RootElement.GetProperty("verificationStatus").GetString());
        }

        var profile = _factory.HostProfiles.Profiles[hostId];
        Assert.Equal(VerificationStatus.Revoked, profile.Verification.Status);
        Assert.Contains(profile.DomainEvents.OfType<HostVerificationRevoked>(),
            evt => evt.Reason == "Documents expired");
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task RevokeHostVerification_WhenAlreadyUnverified_IsIdempotent()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var hostId = _factory.SeedHostProfile();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/hosts/{hostId}/revoke",
            new { reason = "No badge yet" },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            Assert.Equal("UNVERIFIED", json.RootElement.GetProperty("verificationStatus").GetString());
        }

        Assert.Empty(_factory.HostProfiles.Profiles[hostId].DomainEvents.OfType<HostVerificationRevoked>());
        Assert.Equal(0, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task RevokeHostVerification_RepeatedByAdmin_IsIdempotent()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var hostId = _factory.SeedVerifiedHostProfile();
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(adminId, "ADMIN");
        var url = $"/api/v1/admin/hosts/{hostId}/revoke";

        using var first = await client.SendAsync(HttpHelpers.Post(url, new { reason = "First" }, token));
        using var second = await client.SendAsync(HttpHelpers.Post(url, new { reason = "Repeat" }, token));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Single(_factory.HostProfiles.Profiles[hostId].DomainEvents.OfType<HostVerificationRevoked>());
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task VerifyHost_WithOverlongReason_Returns400()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var hostId = _factory.SeedHostProfile();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/hosts/{hostId}/verify",
            new { reason = new string('x', 501) },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => string.Equals(field, "Reason", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SuspendUser_ByAdmin_Returns200AndSuspendsAccount()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var targetId = _factory.SeedUser();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/users/{targetId}/suspend",
            new { reason = "Abuse" },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            Assert.Equal("SUSPENDED", json.RootElement.GetProperty("status").GetString());
        }

        Assert.Equal(
            Domain.IdentityAndAccess.UserAccountAggregate.Enums.AccountStatus.Suspended,
            _factory.Accounts.Accounts[targetId].Status);
    }

    [Fact]
    public async Task SuspendUser_SelfSuspension_Returns409()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/users/{adminId}/suspend",
            new { reason = "Lockout" },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Admin.CannotSuspendSelf"));
    }

    [Fact]
    public async Task ReinstateUser_ByAdmin_Returns200AndActivatesAccount()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var targetId = _factory.SeedUser(
            status: Domain.IdentityAndAccess.UserAccountAggregate.Enums.AccountStatus.Suspended);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/users/{targetId}/reinstate",
            new { },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            Assert.Equal("ACTIVE", json.RootElement.GetProperty("status").GetString());
        }

        Assert.Equal(
            Domain.IdentityAndAccess.UserAccountAggregate.Enums.AccountStatus.Active,
            _factory.Accounts.Accounts[targetId].Status);
    }

    [Fact]
    public async Task HideReview_ByAdmin_Returns200AndRemovesScoreFromSummary()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var (reviewId, _, _) = _factory.SeedPublishedReviewWithSummary();
        Assert.Equal(1, _factory.RatingSummaries.Summaries.Values.Single().Count);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/reviews/{reviewId}/hide",
            new { reason = "Reported" },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            Assert.Equal("HIDDEN", json.RootElement.GetProperty("status").GetString());
        }

        Assert.Equal(ReviewStatus.Hidden, _factory.Reviews.Reviews[reviewId].Status);
        var summary = _factory.RatingSummaries.Summaries.Values.Single();
        Assert.Equal(0, summary.Count);
        Assert.Contains($"{reviewId}:1", summary.ProcessedReviewKeys);
        Assert.Contains($"{reviewId}:2", summary.ProcessedReviewKeys);
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task HideReview_RepeatedByAdmin_IsIdempotent()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var (reviewId, _, _) = _factory.SeedPublishedReviewWithSummary();
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(adminId, "ADMIN");
        var url = $"/api/v1/admin/reviews/{reviewId}/hide";

        using var first = await client.SendAsync(HttpHelpers.Post(url, new { reason = "First" }, token));
        using var second = await client.SendAsync(HttpHelpers.Post(url, new { reason = "Repeat" }, token));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(0, _factory.RatingSummaries.Summaries.Values.Single().Count);
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task RestoreReview_ByAdmin_RestoresScoreInSummary()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var (reviewId, _, _) = _factory.SeedPublishedReviewWithSummary();
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(adminId, "ADMIN");

        using var hide = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/reviews/{reviewId}/hide",
            new { reason = "Reported" },
            token));
        using var restore = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/reviews/{reviewId}/restore",
            new { },
            token));

        Assert.Equal(HttpStatusCode.OK, hide.StatusCode);
        Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(restore))
        {
            Assert.Equal("PUBLISHED", json.RootElement.GetProperty("status").GetString());
        }

        Assert.Equal(ReviewStatus.Published, _factory.Reviews.Reviews[reviewId].Status);
        Assert.Equal(1, _factory.RatingSummaries.Summaries.Values.Single().Count);
    }

    [Fact]
    public async Task HideReview_ByNonAdmin_Returns403()
    {
        _factory.Reset();
        var guestId = _factory.SeedUser();
        var (reviewId, _, _) = _factory.SeedPublishedReviewWithSummary();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/reviews/{reviewId}/hide",
            new { reason = "Self-hide" },
            _factory.CreateToken(guestId, "GUEST")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ReviewStatus.Published, _factory.Reviews.Reviews[reviewId].Status);
    }

    [Fact]
    public async Task HideReview_ForMissingReview_Returns404()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/reviews/{Guid.NewGuid()}/hide",
            new { reason = "Missing" },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Review.NotFound"));
    }

    [Fact]
    public async Task HideReview_WithoutReason_Returns400()
    {
        _factory.Reset();
        var adminId = _factory.SeedAdmin();
        var (reviewId, _, _) = _factory.SeedPublishedReviewWithSummary();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/admin/reviews/{reviewId}/hide",
            new { reason = "" },
            _factory.CreateToken(adminId, "ADMIN")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => string.Equals(field, "Reason", StringComparison.OrdinalIgnoreCase));
    }
}
