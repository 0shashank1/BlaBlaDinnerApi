using System.Net;
using BlaBlaDinner.Api.IntegrationTests.Infrastructure;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using Xunit;
using Role = BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums.Role;

namespace BlaBlaDinner.Api.IntegrationTests;

/// <summary>
/// Host-facing HTTP coverage for the private host profile and the anonymous public host profile.
/// </summary>
public sealed class HostProfileApiIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Path = "/api/v1/me/host-profile";
    private readonly ApiFactory _factory = factory;

    [Fact]
    public async Task HostProfileEndpoint_WithoutToken_Returns401()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Get(Path));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task HostProfileEndpoint_WithGuestRole_Returns403()
    {
        _factory.Reset();
        var guestId = _factory.SeedUser(roles: [Role.Guest]);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Get(Path, _factory.CreateToken(guestId, "GUEST")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetHostProfile_WithoutProfile_Returns404()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Get(Path, _factory.CreateToken(hostId, "HOST")));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Profile.NotFound"));
    }

    [Fact]
    public async Task UpsertHostProfile_CreatesProfileForTokenUserAndIsReadable()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");

        using var put = await client.SendAsync(HttpHelpers.Put(Path, Payload("Meera"), token));
        using var get = await client.SendAsync(HttpHelpers.Get(Path, token));

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(put))
        {
            Assert.Equal(hostId, json.RootElement.GetProperty("hostId").GetGuid());
            Assert.Equal("Meera", json.RootElement.GetProperty("displayName").GetString());
            Assert.Equal(
                "UNVERIFIED", json.RootElement.GetProperty("verificationStatus").GetString());
            Assert.Contains(
                json.RootElement.GetProperty("languages").EnumerateArray()
                    .Select(item => item.GetString()),
                value => value == "en-in");
            Assert.Contains(
                json.RootElement.GetProperty("cuisines").EnumerateArray()
                    .Select(item => item.GetString()),
                value => value == "HYDERABADI");
        }

        using (var json = await HttpHelpers.ReadJsonAsync(get))
        {
            Assert.Equal(hostId, json.RootElement.GetProperty("hostId").GetGuid());
            Assert.Equal("Meera", json.RootElement.GetProperty("displayName").GetString());
        }

        var profile = _factory.HostProfiles.Profiles[hostId];
        Assert.Equal(hostId, profile.UserId);
        Assert.Equal("Meera", profile.DisplayName.Value);
        Assert.Equal(VerificationStatus.Unverified, profile.Verification.Status);
        Assert.Equal("IN", profile.HomeBase.CountryCode);
        Assert.Contains(profile.Languages, language => language.Value == "en-in");
        Assert.Contains(profile.CuisineSpecialties, cuisine => cuisine.Value == "HYDERABADI");
        Assert.Equal(2, profile.Version);
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpsertHostProfile_RepeatedCallUpdatesSingleProfile()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");

        using var first = await client.SendAsync(HttpHelpers.Put(Path, Payload("Meera"), token));
        using var second = await client.SendAsync(
            HttpHelpers.Put(Path, Payload("Meera Rao"), token));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(second))
        {
            Assert.Equal("Meera Rao", json.RootElement.GetProperty("displayName").GetString());
        }

        var profile = Assert.Single(_factory.HostProfiles.Profiles.Values);
        Assert.Equal(hostId, profile.UserId);
        Assert.Equal("Meera Rao", profile.DisplayName.Value);
        Assert.Equal(3, profile.Version);
        Assert.Equal(2, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpsertHostProfile_WithInvalidLanguage_Returns400AndDoesNotSave()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Put(
            Path,
            Payload("Meera", language: "english"),
            _factory.CreateToken(hostId, "HOST")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => field == "Profile.Invalid");
        Assert.Empty(_factory.HostProfiles.Profiles);
        Assert.Equal(0, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task PublicHostProfile_IsAnonymousAndReturnsProfile()
    {
        _factory.Reset();
        var hostId = _factory.SeedHostProfile();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Get($"/api/v1/hosts/{hostId}"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await HttpHelpers.ReadJsonAsync(response);
        Assert.Equal(hostId, json.RootElement.GetProperty("hostId").GetGuid());
        Assert.Equal("Integration Host", json.RootElement.GetProperty("displayName").GetString());
        Assert.Equal("UNVERIFIED", json.RootElement.GetProperty("verificationStatus").GetString());
    }

    [Fact]
    public async Task PublicHostProfile_WithInvalidGuid_Returns400()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Get("/api/v1/hosts/not-a-guid"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => field == "Profile.Invalid");
    }

    [Fact]
    public async Task PublicHostProfile_ForMissingHost_Returns404()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Get($"/api/v1/hosts/{Guid.NewGuid()}"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Profile.NotFound"));
    }

    private static object Payload(string displayName, string language = "en-IN") => new
    {
        displayName,
        bio = "Cooking for friends",
        languages = new[] { language, "hi-IN" },
        cuisines = new[] { "HYDERABADI", "SOUTH_INDIAN" },
        homeBase = new { city = "Hyderabad", region = "Telangana", countryCode = "IN" }
    };
}
