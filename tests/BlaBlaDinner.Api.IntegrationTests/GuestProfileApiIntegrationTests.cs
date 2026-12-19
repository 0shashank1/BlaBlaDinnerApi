using System.Net;
using System.Text.Json;
using BlaBlaDinner.Api.IntegrationTests.Infrastructure;
using BlaBlaDinner.Domain.Profiles.ValueObjects;
using Xunit;

namespace BlaBlaDinner.Api.IntegrationTests;

/// <summary>
/// Guest-facing HTTP coverage: role policy, token-derived identity, profile upsert/read,
/// controlled vocabularies, and validation through the real pipeline.
/// </summary>
public sealed class GuestProfileApiIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Path = "/api/v1/me/guest-profile";
    private readonly ApiFactory _factory = factory;

    [Fact]
    public async Task GuestProfileEndpoint_WithoutToken_Returns401()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Get(Path));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GuestProfileEndpoint_WithHostRole_Returns403()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Domain.IdentityAndAccess.UserAccountAggregate.Enums.Role.Host]);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Get(Path, _factory.CreateToken(hostId, "HOST")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetGuestProfile_WithoutProfile_Returns404()
    {
        _factory.Reset();
        var guestId = _factory.SeedUser();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Get(Path, _factory.CreateToken(guestId, "GUEST")));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Profile.NotFound"));
    }

    [Fact]
    public async Task UpsertGuestProfile_CreatesProfileForTokenUserAndIsReadable()
    {
        _factory.Reset();
        var guestId = _factory.SeedUser();
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(guestId, "GUEST");

        using var put = await client.SendAsync(
            HttpHelpers.Put(Path, Payload("Asha"), token));
        using var get = await client.SendAsync(HttpHelpers.Get(Path, token));

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(put))
        {
            Assert.Equal(guestId, json.RootElement.GetProperty("guestId").GetGuid());
            Assert.Equal("Asha", json.RootElement.GetProperty("displayName").GetString());
            Assert.Contains(
                ReadStrings(json.RootElement.GetProperty("dietaryPreferences")),
                value => value == "VEGETARIAN");
            Assert.Contains(
                ReadStrings(json.RootElement.GetProperty("allergies")),
                value => value == "PEANUTS");
            Assert.Equal(
                "Hyderabad",
                json.RootElement.GetProperty("homeBase").GetProperty("city").GetString());
        }

        using (var json = await HttpHelpers.ReadJsonAsync(get))
        {
            Assert.Equal(guestId, json.RootElement.GetProperty("guestId").GetGuid());
            Assert.Equal("Asha", json.RootElement.GetProperty("displayName").GetString());
        }

        var profile = _factory.GuestProfiles.Profiles[guestId];
        Assert.Equal(guestId, profile.UserId);
        Assert.Equal("Asha", profile.DisplayName.Value);
        Assert.Contains(DietaryTag.Vegetarian, profile.DietaryPreferences);
        Assert.Contains(Allergen.Peanuts, profile.Allergies);
        Assert.Equal("IN", profile.HomeBase.CountryCode);
        Assert.Equal(2, profile.Version);
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpsertGuestProfile_RepeatedCallUpdatesSingleProfile()
    {
        _factory.Reset();
        var guestId = _factory.SeedUser();
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(guestId, "GUEST");

        using var first = await client.SendAsync(
            HttpHelpers.Put(Path, Payload("Asha"), token));
        using var second = await client.SendAsync(
            HttpHelpers.Put(Path, Payload("Asha Rao"), token));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(second))
        {
            Assert.Equal("Asha Rao", json.RootElement.GetProperty("displayName").GetString());
        }

        var profile = Assert.Single(_factory.GuestProfiles.Profiles.Values);
        Assert.Equal(guestId, profile.UserId);
        Assert.Equal("Asha Rao", profile.DisplayName.Value);
        Assert.Equal(3, profile.Version);
        Assert.Equal(2, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpsertGuestProfile_WithInvalidHomeBase_Returns400AndDoesNotSave()
    {
        _factory.Reset();
        var guestId = _factory.SeedUser();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Put(
            Path,
            Payload("Asha", countryCode: "IND"),
            _factory.CreateToken(guestId, "GUEST")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => field.Contains("HomeBase", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(_factory.GuestProfiles.Profiles);
        Assert.Equal(0, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task UpsertGuestProfile_WithUnknownDietaryPreference_Returns400AndDoesNotSave()
    {
        _factory.Reset();
        var guestId = _factory.SeedUser();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Put(
            Path,
            new
            {
                displayName = "Asha",
                bio = "Food explorer",
                dietaryPreferences = new[] { "UNKNOWN" },
                allergies = Array.Empty<string>(),
                homeBase = new { city = "Hyderabad", region = "Telangana", countryCode = "IN" }
            },
            _factory.CreateToken(guestId, "GUEST")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => field == "Common.UnknownEnumeration");
        Assert.Empty(_factory.GuestProfiles.Profiles);
        Assert.Equal(0, _factory.UnitOfWork.SaveCount);
    }

    private static object Payload(
        string displayName, string city = "Hyderabad", string countryCode = "IN") =>
        new
        {
            displayName,
            bio = "Food explorer",
            dietaryPreferences = new[] { "VEGETARIAN" },
            allergies = new[] { "PEANUTS" },
            homeBase = new { city, region = "Telangana", countryCode }
        };

    private static IReadOnlyList<string> ReadStrings(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetString()!).ToList();
}
