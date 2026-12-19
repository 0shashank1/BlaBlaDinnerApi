using System.Net;
using BlaBlaDinner.Api.IntegrationTests.Infrastructure;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Events;
using Xunit;
using Role = BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums.Role;
using AccountStatus = BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums.AccountStatus;

namespace BlaBlaDinner.Api.IntegrationTests;

/// <summary>
/// Self-service HOST role grant through the real HTTP pipeline, including the rotated token and
/// the derived host profile.
/// </summary>
public sealed class HostRoleApiIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Path = "/api/v1/me/roles/host";
    private readonly ApiFactory _factory = factory;

    [Fact]
    public async Task GrantHostRole_WithoutToken_Returns401()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(Path));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GrantHostRole_ByGuest_AddsRoleCreatesHostProfileAndIssuesUsableToken()
    {
        _factory.Reset();
        var userId = _factory.SeedUser();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Post(Path, null, _factory.CreateToken(userId, "GUEST")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string newToken;
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            Assert.Equal(userId, json.RootElement.GetProperty("id").GetGuid());
            var roles = json.RootElement.GetProperty("roles")
                .EnumerateArray().Select(role => role.GetString()).ToList();
            Assert.Contains("GUEST", roles);
            Assert.Contains("HOST", roles);
            newToken = json.RootElement.GetProperty("token").GetString()!;
            Assert.False(string.IsNullOrWhiteSpace(newToken));
        }

        Assert.Contains(Role.Host, _factory.Accounts.Accounts[userId].Roles);
        Assert.Contains(
            _factory.Accounts.Accounts[userId].DomainEvents.OfType<HostRoleGranted>(),
            evt => evt.AggregateId == userId);
        Assert.True(_factory.HostProfiles.Profiles.ContainsKey(userId));
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);

        using var hostProfile = await client.SendAsync(HttpHelpers.Get("/api/v1/me/host-profile", newToken));
        Assert.Equal(HttpStatusCode.OK, hostProfile.StatusCode);
    }

    [Fact]
    public async Task GrantHostRole_UsesGuestDisplayNameForNewHostProfile()
    {
        _factory.Reset();
        var userId = _factory.SeedGuestProfile("Guest Name");
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Post(Path, null, _factory.CreateToken(userId, "GUEST")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            "Guest Name", _factory.HostProfiles.Profiles[userId].DisplayName.Value);
    }

    [Fact]
    public async Task GrantHostRole_WhenAlreadyHost_IsIdempotent()
    {
        _factory.Reset();
        var userId = _factory.SeedUser(roles: [Role.Guest, Role.Host]);
        _factory.SeedHostProfile(userId, "Existing Host");
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Post(Path, null, _factory.CreateToken(userId, "HOST")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            Assert.Contains(
                json.RootElement.GetProperty("roles").EnumerateArray()
                    .Select(role => role.GetString()),
                role => role == "HOST");
        }

        var account = _factory.Accounts.Accounts[userId];
        Assert.Contains(Role.Host, account.Roles);
        Assert.Empty(account.DomainEvents.OfType<HostRoleGranted>());
        Assert.Equal("Existing Host", _factory.HostProfiles.Profiles[userId].DisplayName.Value);
    }

    [Fact]
    public async Task GrantHostRole_ForSuspendedAccount_Returns409AndDoesNotCreateProfile()
    {
        _factory.Reset();
        var userId = _factory.SeedUser(
            roles: [Role.Guest], status: AccountStatus.Suspended);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Post(Path, null, _factory.CreateToken(userId, "GUEST")));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "IAM.Suspended"));
        Assert.DoesNotContain(Role.Host, _factory.Accounts.Accounts[userId].Roles);
        Assert.Empty(_factory.HostProfiles.Profiles);
        Assert.Equal(0, _factory.UnitOfWork.SaveCount);
    }
}
