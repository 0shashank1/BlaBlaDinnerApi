using System.Net;
using BlaBlaDinner.Api.IntegrationTests.Infrastructure;
using Xunit;
using Role = BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums.Role;

namespace BlaBlaDinner.Api.IntegrationTests;

/// <summary>
/// Anonymous discovery coverage: published dinner search, server-side filtering, and public
/// dinner details with private drafts hidden.
/// </summary>
public sealed class DiscoveryApiIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory = factory;

    [Fact]
    public async Task SearchDinners_IsAnonymousAndReturnsPublishedDinner()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var dinnerId = await DinnerTestData.CreatePublishedDinnerAsync(
            client, _factory.CreateToken(hostId, "HOST"), "Neighborhood dinner");

        using var response = await client.SendAsync(HttpHelpers.Get(
            "/api/v1/discovery/dinners" +
            "?lat=17.385&lng=78.486&radiusKm=25&slots=2&bookingMode=INSTANT&sort=nearest"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await HttpHelpers.ReadJsonAsync(response);
        Assert.Equal("nearest", json.RootElement.GetProperty("query").GetProperty("sort").GetString());
        Assert.Equal(2, json.RootElement.GetProperty("query").GetProperty("requiredSlots").GetInt32());
        var result = Assert.Single(json.RootElement.GetProperty("results").EnumerateArray());
        Assert.Equal(dinnerId, Guid.Parse(result.GetProperty("dinnerId").GetString()!));
        Assert.Equal("Neighborhood dinner", result.GetProperty("title").GetString());
        Assert.Equal(6, result.GetProperty("availableSlots").GetInt32());
        Assert.Equal(2500, result.GetProperty("pricePerSlot").GetProperty("amount").GetInt32());
        Assert.Equal("INSTANT", result.GetProperty("bookingMode").GetString());
        Assert.Contains(
            result.GetProperty("cuisineTags").EnumerateArray().Select(value => value.GetString()),
            value => value == "HYDERABADI");
        Assert.Contains(
            result.GetProperty("dietaryTags").EnumerateArray().Select(value => value.GetString()),
            value => value == "VEGETARIAN");
    }

    [Fact]
    public async Task SearchDinners_WithCuisineFilter_ExcludesNonMatchingDinners()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var hyderabadiId = await DinnerTestData.CreatePublishedDinnerAsync(
            client, token, "Hyderabadi dinner", cuisineTags: ["HYDERABADI"]);
        await DinnerTestData.CreatePublishedDinnerAsync(
            client, token, "Italian dinner", cuisineTags: ["ITALIAN"]);

        using var response = await client.SendAsync(HttpHelpers.Get(
            "/api/v1/discovery/dinners?cuisine=HYDERABADI"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await HttpHelpers.ReadJsonAsync(response);
        var result = Assert.Single(json.RootElement.GetProperty("results").EnumerateArray());
        Assert.Equal(hyderabadiId, Guid.Parse(result.GetProperty("dinnerId").GetString()!));
        Assert.Equal("Hyderabadi dinner", result.GetProperty("title").GetString());
    }

    [Fact]
    public async Task SearchDinners_WithInvalidLatitude_Returns400()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Get("/api/v1/discovery/dinners?lat=91"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => field == "Discovery.Lat");
    }

    [Fact]
    public async Task GetDinnerDetails_IsAnonymousAndReturnsPublishedDinner()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var dinnerId = await DinnerTestData.CreatePublishedDinnerAsync(client, token);

        using var response = await client.SendAsync(HttpHelpers.Get($"/api/v1/dinners/{dinnerId}"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await HttpHelpers.ReadJsonAsync(response);
        var root = json.RootElement;
        Assert.Equal(dinnerId, Guid.Parse(root.GetProperty("dinnerId").GetString()!));
        Assert.Equal(hostId, Guid.Parse(root.GetProperty("hostId").GetString()!));
        Assert.Equal("PUBLISHED", root.GetProperty("status").GetString());
        Assert.Equal("Asia/Kolkata", root.GetProperty("timeZone").GetString());
        Assert.Equal("Banjara Hills", root.GetProperty("publicArea").GetProperty("locality").GetString());
        Assert.Equal(6, root.GetProperty("capacity").GetProperty("totalSlots").GetInt32());
        Assert.Equal(2500, root.GetProperty("pricePerSlot").GetProperty("amount").GetInt32());
        Assert.Equal("INSTANT", root.GetProperty("bookingMode").GetString());
        Assert.Contains(
            root.GetProperty("cuisineTags").EnumerateArray().Select(value => value.GetString()),
            value => value == "HYDERABADI");
    }

    [Fact]
    public async Task GetDinnerDetails_ForPrivateDraft_Returns404()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var menuId = await DinnerTestData.CreateActiveMenuAsync(client, token);
        using var draft = await client.SendAsync(
            HttpHelpers.Post("/api/v1/dinners", DinnerTestData.Draft(menuId), token));
        Guid dinnerId;
        using (var json = await HttpHelpers.ReadJsonAsync(draft))
        {
            dinnerId = json.RootElement.GetProperty("id").GetGuid();
        }

        using var response = await client.SendAsync(HttpHelpers.Get($"/api/v1/dinners/{dinnerId}"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Dinner.NotFound"));
    }

    [Fact]
    public async Task GetDinnerDetails_ForMissingDinner_Returns404()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Get($"/api/v1/dinners/{Guid.NewGuid()}"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Dinner.NotFound"));
    }
}
