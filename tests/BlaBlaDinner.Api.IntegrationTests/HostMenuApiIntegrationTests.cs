using System.Net;
using System.Text.Json;
using BlaBlaDinner.Api.IntegrationTests.Infrastructure;
using Xunit;
using Role = BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums.Role;

namespace BlaBlaDinner.Api.IntegrationTests;

/// <summary>
/// Host-owned menu HTTP coverage: canonical and compatibility creation routes, role policy,
/// token-derived ownership, validation, and host-scoped reads.
/// </summary>
public sealed class HostMenuApiIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory = factory;

    [Fact]
    public async Task CreateMenu_WithoutToken_Returns401()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(
            HttpHelpers.Post("/api/v1/menus", Payload("Autumn dinner")));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateMenu_ByHost_UsesTokenIdentityAndPersistsSections()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            "/api/v1/menus",
            Payload("Autumn dinner"),
            _factory.CreateToken(hostId, "HOST")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Guid menuId;
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            menuId = json.RootElement.GetProperty("id").GetGuid();
            Assert.Equal(hostId, json.RootElement.GetProperty("hostId").GetGuid());
            Assert.Equal("Autumn dinner", json.RootElement.GetProperty("title").GetString());
            Assert.Equal("HYDERABADI", json.RootElement.GetProperty("cuisine").GetString());

            var section = Assert.Single(json.RootElement.GetProperty("sections").EnumerateArray());
            Assert.Equal("Starter", section.GetProperty("name").GetString());
            var item = Assert.Single(section.GetProperty("items").EnumerateArray());
            Assert.Equal("Samosa", item.GetProperty("name").GetString());
            Assert.Equal("MEDIUM", item.GetProperty("spiceLevel").GetString());
            Assert.Contains(
                ReadStrings(item.GetProperty("dietaryTags")), value => value == "VEGETARIAN");
            Assert.Contains(
                ReadStrings(item.GetProperty("allergens")), value => value == "GLUTEN");
        }

        var menu = _factory.Menus.Menus[menuId];
        Assert.Equal(hostId, menu.HostId.Value);
        Assert.Equal("Autumn dinner", menu.Title.Value);
        Assert.Equal(1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateMenu_CompatibilityRoute_WithMatchingHostId_Succeeds()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/hosts/{hostId}/menus",
            Payload("Compatibility menu"),
            _factory.CreateToken(hostId, "HOST")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await HttpHelpers.ReadJsonAsync(response);
        Assert.Equal(hostId, json.RootElement.GetProperty("hostId").GetGuid());
    }

    [Fact]
    public async Task CreateMenu_CompatibilityRoute_WithMismatchedHostId_Returns409()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"/api/v1/hosts/{Guid.NewGuid()}/menus",
            Payload("Not my menu"),
            _factory.CreateToken(hostId, "HOST")));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Menu.NotOwner"));
        Assert.Empty(_factory.Menus.Menus);
        Assert.Equal(0, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateMenu_ByGuest_Returns403()
    {
        _factory.Reset();
        var guestId = _factory.SeedUser();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            "/api/v1/menus",
            Payload("Guest attempt"),
            _factory.CreateToken(guestId, "GUEST")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(_factory.Menus.Menus);
    }

    [Fact]
    public async Task CreateMenu_WithEmptyTitle_Returns400AndDoesNotSave()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            "/api/v1/menus",
            Payload(string.Empty),
            _factory.CreateToken(hostId, "HOST")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => string.Equals(field, "Title", StringComparison.OrdinalIgnoreCase));
        Assert.Empty(_factory.Menus.Menus);
        Assert.Equal(0, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task ListAndGetMenus_AreScopedToTokenHost()
    {
        _factory.Reset();
        var firstHostId = _factory.SeedUser(roles: [Role.Host]);
        var secondHostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var firstToken = _factory.CreateToken(firstHostId, "HOST");
        var secondToken = _factory.CreateToken(secondHostId, "HOST");

        using var firstCreate = await client.SendAsync(HttpHelpers.Post(
            "/api/v1/menus", Payload("First menu"), firstToken));
        using var secondCreate = await client.SendAsync(HttpHelpers.Post(
            "/api/v1/menus", Payload("Second menu"), secondToken));
        Assert.Equal(HttpStatusCode.OK, firstCreate.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondCreate.StatusCode);

        Guid firstMenuId;
        Guid secondMenuId;
        using (var json = await HttpHelpers.ReadJsonAsync(firstCreate))
        {
            firstMenuId = json.RootElement.GetProperty("id").GetGuid();
        }

        using (var json = await HttpHelpers.ReadJsonAsync(secondCreate))
        {
            secondMenuId = json.RootElement.GetProperty("id").GetGuid();
        }

        using var list = await client.SendAsync(HttpHelpers.Get("/api/v1/menus", firstToken));
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(list))
        {
            var menu = Assert.Single(json.RootElement.EnumerateArray());
            Assert.Equal(firstMenuId, menu.GetProperty("id").GetGuid());
        }

        using var getOwn = await client.SendAsync(
            HttpHelpers.Get($"/api/v1/menus/{firstMenuId}", firstToken));
        Assert.Equal(HttpStatusCode.OK, getOwn.StatusCode);

        using var getOther = await client.SendAsync(
            HttpHelpers.Get($"/api/v1/menus/{secondMenuId}", firstToken));
        Assert.Equal(HttpStatusCode.Conflict, getOther.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(getOther, "Menu.NotOwner"));
    }

    private static object Payload(string title) => new
    {
        title,
        description = "A seasonal menu",
        cuisine = "HYDERABADI",
        sections = new[]
        {
            new
            {
                name = "Starter",
                courseType = "STARTER",
                description = "Small plates",
                items = new[]
                {
                    new
                    {
                        name = "Samosa",
                        description = "Spiced potato pastry",
                        dietaryTags = new[] { "VEGETARIAN" },
                        allergens = new[] { "GLUTEN" },
                        spiceLevel = "MEDIUM"
                    }
                }
            }
        }
    };

    private static IReadOnlyList<string> ReadStrings(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetString()!).ToList();
}
