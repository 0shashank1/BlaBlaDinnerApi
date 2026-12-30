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
    public async Task SearchDinners_UsesKeysetCursorWithoutDuplicatesOrGaps()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");

        var first = await DinnerTestData.CreatePublishedDinnerAsync(
            client, token, "First dinner", startInHours: 24, latitude: 17.413, longitude: 78.448);
        var second = await DinnerTestData.CreatePublishedDinnerAsync(
            client, token, "Second dinner", startInHours: 48, latitude: 17.430, longitude: 78.410);
        var third = await DinnerTestData.CreatePublishedDinnerAsync(
            client, token, "Third dinner", startInHours: 72, latitude: 17.440, longitude: 78.350);

        var seen = new List<Guid>();
        string? cursor = null;
        int pages = 0;
        do
        {
            var url = "/api/v1/discovery/dinners?lat=17.385&lng=78.486&radiusKm=25&sort=nearest&limit=2" +
                      (cursor is null ? "" : "&cursor=" + Uri.EscapeDataString(cursor));
            using var response = await client.SendAsync(HttpHelpers.Get(url));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var json = await HttpHelpers.ReadJsonAsync(response);
            var results = json.RootElement.GetProperty("results").EnumerateArray().ToList();
            Assert.True(results.Count > 0 && results.Count <= 2);
            seen.AddRange(results.Select(result => result.GetProperty("dinnerId").GetGuid()));
            cursor = json.RootElement.GetProperty("page").GetProperty("nextCursor").GetString();
            pages++;
        }
        while (cursor is not null && pages < 10);

        Assert.Null(cursor);
        Assert.Equal(3, seen.Count);
        Assert.Equal(new[] { first, second, third }, seen);
        Assert.Equal(seen.Count, seen.Distinct().Count());
    }

    [Fact]
    public async Task SearchDinners_AppliesPriceDietaryAndDateFilters()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");

        var affordable = await DinnerTestData.CreatePublishedDinnerAsync(
            client, token, "Affordable dinner", dietaryTags: ["VEGETARIAN"], priceAmount: 1500, startInHours: 24);
        await DinnerTestData.CreatePublishedDinnerAsync(
            client, token, "Expensive dinner", dietaryTags: ["VEGETARIAN"], priceAmount: 9000, startInHours: 48);
        await DinnerTestData.CreatePublishedDinnerAsync(
            client, token, "Non-veg dinner", dietaryTags: ["NON_VEGETARIAN"], priceAmount: 1500, startInHours: 72);

        var url = "/api/v1/discovery/dinners?maxPrice=2000&dietary=VEGETARIAN&from=" +
                  Uri.EscapeDataString(DateTime.UtcNow.AddHours(12).ToString("O")) + "&limit=10";
        using var response = await client.SendAsync(HttpHelpers.Get(url));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await HttpHelpers.ReadJsonAsync(response);
        var result = Assert.Single(json.RootElement.GetProperty("results").EnumerateArray());
        Assert.Equal(affordable, result.GetProperty("dinnerId").GetGuid());
    }

    [Fact]
    public async Task SearchDinners_WithInvalidCursorOrMismatchedSort_Returns400()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var invalid = await client.SendAsync(HttpHelpers.Get(
            "/api/v1/discovery/dinners?cursor=not-a-valid-cursor"));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(invalid),
            field => field == "Discovery.Cursor");

        using var mismatch = await client.SendAsync(HttpHelpers.Get(
            "/api/v1/discovery/dinners?sort=price&cursor=" +
            Uri.EscapeDataString(Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(
                "{\"sort\":\"soonest\",\"startAtUtc\":\"2027-01-01T00:00:00Z\",\"dinnerId\":\"11111111-1111-4111-8111-111111111111\"}")))));
        Assert.Equal(HttpStatusCode.BadRequest, mismatch.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(mismatch),
            field => field == "Discovery.Cursor");
    }

    [Fact]
    public async Task SearchDinners_WithNearestSortWithoutPoint_Returns400()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Get("/api/v1/discovery/dinners?sort=nearest"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => field == "Discovery.Sort");
    }

    [Fact]
    public async Task SearchDinners_WithInvalidLimitOrRadius_Returns400()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var limit = await client.SendAsync(HttpHelpers.Get("/api/v1/discovery/dinners?limit=101"));
        Assert.Equal(HttpStatusCode.BadRequest, limit.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(limit),
            field => field == "Discovery.Limit");

        using var radius = await client.SendAsync(HttpHelpers.Get("/api/v1/discovery/dinners?radiusKm=201"));
        Assert.Equal(HttpStatusCode.BadRequest, radius.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(radius),
            field => field == "Discovery.RadiusKm");
    }

    [Fact]
    public async Task SearchDinners_SetsShortCacheControlHeader()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Get("/api/v1/discovery/dinners"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("public, max-age=15", response.Headers.CacheControl?.ToString());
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
