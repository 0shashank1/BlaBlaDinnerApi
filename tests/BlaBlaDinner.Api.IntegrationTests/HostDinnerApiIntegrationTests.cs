using System.Net;
using BlaBlaDinner.Api.IntegrationTests.Infrastructure;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using Xunit;
using Role = BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.Enums.Role;

namespace BlaBlaDinner.Api.IntegrationTests;

/// <summary>
/// Host dinner-authoring coverage through the real HTTP pipeline: role policy, token-derived
/// ownership, draft configuration, publication, completion, and host-scoped queries.
/// </summary>
public sealed class HostDinnerApiIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string DinnersPath = "/api/v1/dinners";
    private readonly ApiFactory _factory = factory;

    [Fact]
    public async Task DraftDinner_WithoutToken_Returns401()
    {
        _factory.Reset();
        using var client = _factory.CreateClient();
        var menuId = Guid.NewGuid();

        using var response = await client.SendAsync(
            HttpHelpers.Post(DinnersPath, DinnerTestData.Draft(menuId)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DraftDinner_ByGuest_Returns403()
    {
        _factory.Reset();
        var guestId = _factory.SeedUser();
        using var client = _factory.CreateClient();

        using var response = await client.SendAsync(HttpHelpers.Post(
            DinnersPath,
            DinnerTestData.Draft(Guid.NewGuid()),
            _factory.CreateToken(guestId, "GUEST")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(_factory.Dinners.Dinners);
    }

    [Fact]
    public async Task DraftDinner_ByHost_UsesTokenIdentityAndPersistsConfiguration()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var menuId = await DinnerTestData.CreateActiveMenuAsync(client, token);

        using var response = await client.SendAsync(HttpHelpers.Post(
            DinnersPath, DinnerTestData.Draft(menuId, "Spring dinner"), token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Guid dinnerId;
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            dinnerId = json.RootElement.GetProperty("id").GetGuid();
            Assert.Equal(hostId, json.RootElement.GetProperty("hostId").GetGuid());
            Assert.Equal(menuId, json.RootElement.GetProperty("menuId").GetGuid());
            Assert.Equal("Spring dinner", json.RootElement.GetProperty("title").GetString());
            Assert.Equal("DRAFT", json.RootElement.GetProperty("status").GetString());
            Assert.Equal(6, json.RootElement.GetProperty("capacity")
                .GetProperty("totalSlots").GetInt32());
            Assert.Equal(2500, json.RootElement.GetProperty("pricePerSlot")
                .GetProperty("amount").GetInt32());
            Assert.Equal("INSTANT", json.RootElement.GetProperty("bookingPolicy")
                .GetProperty("mode").GetString());
        }

        var dinner = _factory.Dinners.Dinners[dinnerId];
        Assert.Equal(hostId, dinner.HostId.Value);
        Assert.Equal(menuId, dinner.MenuRef.MenuId);
        Assert.Equal(DinnerStatus.Draft, dinner.Status);
    }

    [Fact]
    public async Task DraftDinner_WithMenuOwnedByAnotherHost_Returns409()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        var otherHostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var otherMenuId = await DinnerTestData.CreateActiveMenuAsync(
            client, _factory.CreateToken(otherHostId, "HOST"));

        using var response = await client.SendAsync(HttpHelpers.Post(
            DinnersPath, DinnerTestData.Draft(otherMenuId), token));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Menu.NotOwner"));
        Assert.Empty(_factory.Dinners.Dinners);
    }

    [Fact]
    public async Task DraftDinner_WithInvalidSchedule_Returns400AndDoesNotSave()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var menuId = await DinnerTestData.CreateActiveMenuAsync(client, token);
        var now = DateTime.UtcNow;

        using var response = await client.SendAsync(HttpHelpers.Post(
            DinnersPath,
            DinnerTestData.Draft(
                menuId,
                schedule: DinnerTestData.Schedule(
                    now.AddHours(1), now.AddHours(2), now.AddHours(3))),
            token));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => field == "Dinner.Invalid");
        Assert.Empty(_factory.Dinners.Dinners);
    }

    [Fact]
    public async Task SetDinnerScheduleCapacityPriceAndPolicies_UpdateDraft()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var menuId = await DinnerTestData.CreateActiveMenuAsync(client, token);

        using var draft = await client.SendAsync(HttpHelpers.Post(DinnersPath, new
        {
            menuId,
            title = "Bare draft",
            description = "Configured step by step",
            schedule = (object?)null,
            capacity = (object?)null,
            pricePerSlot = (object?)null,
            bookingPolicy = (object?)null,
            cancellationPolicy = (object?)null
        }, token));
        Assert.Equal(HttpStatusCode.OK, draft.StatusCode);
        Guid dinnerId;
        using (var json = await HttpHelpers.ReadJsonAsync(draft))
        {
            dinnerId = json.RootElement.GetProperty("id").GetGuid();
        }

        var times = DinnerTestData.Times();
        using var schedule = await client.SendAsync(HttpHelpers.Put(
            $"{DinnersPath}/{dinnerId}/schedule",
            DinnerTestData.Schedule(times.Start, times.End, times.BookingCloses),
            token));
        Assert.Equal(HttpStatusCode.OK, schedule.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(schedule))
        {
            Assert.Equal("Asia/Kolkata", json.RootElement.GetProperty("schedule")
                .GetProperty("timeZone").GetString());
        }

        using var firstPrice = await client.SendAsync(HttpHelpers.Put(
            $"{DinnersPath}/{dinnerId}/capacity-price",
            new
            {
                totalSlots = 6,
                minSlotsPerBooking = 1,
                maxSlotsPerBooking = 4,
                pricePerSlot = new { amount = 3000, currency = "INR" }
            },
            token));
        Assert.Equal(HttpStatusCode.OK, firstPrice.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(firstPrice))
        {
            Assert.Equal(1, json.RootElement.GetProperty("pricingVersion").GetInt32());
        }

        using var secondPrice = await client.SendAsync(HttpHelpers.Put(
            $"{DinnersPath}/{dinnerId}/capacity-price",
            new
            {
                totalSlots = 8,
                minSlotsPerBooking = 2,
                maxSlotsPerBooking = 4,
                pricePerSlot = new { amount = 3500, currency = "INR" }
            },
            token));
        Assert.Equal(HttpStatusCode.OK, secondPrice.StatusCode);

        using var policies = await client.SendAsync(HttpHelpers.Put(
            $"{DinnersPath}/{dinnerId}/policies",
            DinnerTestData.Policies(
                "REQUIRES_APPROVAL",
                cuisineTags: ["ITALIAN"],
                dietaryTags: ["VEGAN"]),
            token));
        Assert.Equal(HttpStatusCode.OK, policies.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(policies))
        {
            Assert.Equal("REQUIRES_APPROVAL", json.RootElement.GetProperty("bookingPolicy")
                .GetProperty("mode").GetString());
            Assert.Contains(
                json.RootElement.GetProperty("cuisineTags").EnumerateArray()
                    .Select(value => value.GetString()),
                value => value == "ITALIAN");
        }

        var dinner = _factory.Dinners.Dinners[dinnerId];
        Assert.Equal(8, dinner.Capacity!.TotalSlots);
        Assert.Equal(3500, dinner.Pricing!.PricePerSlot.Amount);
        Assert.Equal(2, dinner.Pricing.PricingVersion);
    }

    [Fact]
    public async Task SetCapacityAndPrice_WithInvalidCurrency_Returns400AndDoesNotSave()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var dinnerId = await DinnerTestData.CreatePublishedDinnerAsync(client, token);

        using var response = await client.SendAsync(HttpHelpers.Put(
            $"{DinnersPath}/{dinnerId}/capacity-price",
            new
            {
                totalSlots = 6,
                minSlotsPerBooking = 1,
                maxSlotsPerBooking = 4,
                pricePerSlot = new { amount = 2500, currency = "IN" }
            },
            token));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => field == "Currency");
        Assert.Equal(2500, _factory.Dinners.Dinners[dinnerId].Pricing!.PricePerSlot.Amount);
    }

    [Fact]
    public async Task ConfigureAndPublishDinner_ByHost_ProducesPublishedDinner()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var menuId = await DinnerTestData.CreateActiveMenuAsync(client, token);

        using var draft = await client.SendAsync(HttpHelpers.Post(
            DinnersPath, DinnerTestData.Draft(menuId, "Harvest dinner"), token));
        Assert.Equal(HttpStatusCode.OK, draft.StatusCode);
        Guid dinnerId;
        using (var json = await HttpHelpers.ReadJsonAsync(draft))
        {
            dinnerId = json.RootElement.GetProperty("id").GetGuid();
        }

        using var venue = await client.SendAsync(HttpHelpers.Put(
            $"{DinnersPath}/{dinnerId}/venue", DinnerTestData.Venue(), token));
        Assert.Equal(HttpStatusCode.OK, venue.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(venue))
        {
            var publicArea = json.RootElement.GetProperty("venue")
                .GetProperty("publicArea");
            Assert.Equal(500, publicArea.GetProperty("radiusMeters").GetInt32());
            Assert.Equal("Banjara Hills", publicArea.GetProperty("locality").GetString());
        }

        var savesBeforePublish = _factory.UnitOfWork.SaveCount;
        using var publish = await client.SendAsync(
            HttpHelpers.Post($"{DinnersPath}/{dinnerId}/publish", null, token));

        Assert.Equal(HttpStatusCode.OK, publish.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(publish))
        {
            Assert.Equal("PUBLISHED", json.RootElement.GetProperty("status").GetString());
            Assert.Equal(1, json.RootElement.GetProperty("pricingVersion").GetInt32());
            Assert.Equal(6, json.RootElement.GetProperty("availableSlots").GetInt32());
        }

        Assert.Equal(DinnerStatus.Published, _factory.Dinners.Dinners[dinnerId].Status);
        Assert.Equal(savesBeforePublish + 1, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task PublishDinner_WithoutVenue_Returns400AndLeavesDraftUnchanged()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var menuId = await DinnerTestData.CreateActiveMenuAsync(client, token);
        using var draft = await client.SendAsync(HttpHelpers.Post(
            DinnersPath, DinnerTestData.Draft(menuId), token));
        Guid dinnerId;
        using (var json = await HttpHelpers.ReadJsonAsync(draft))
        {
            dinnerId = json.RootElement.GetProperty("id").GetGuid();
        }

        var savesBeforePublish = _factory.UnitOfWork.SaveCount;
        using var response = await client.SendAsync(
            HttpHelpers.Post($"{DinnersPath}/{dinnerId}/publish", null, token));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            await HttpHelpers.ReadValidationFieldsAsync(response),
            field => field == "Dinner.PublicationIncomplete");
        Assert.Equal(DinnerStatus.Draft, _factory.Dinners.Dinners[dinnerId].Status);
        Assert.Equal(savesBeforePublish, _factory.UnitOfWork.SaveCount);
    }

    [Fact]
    public async Task SetVenue_ByAnotherHost_Returns409AndDoesNotChangeDinner()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        var otherHostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var dinnerId = await DinnerTestData.CreatePublishedDinnerAsync(client, token, "Owned dinner");

        using var response = await client.SendAsync(HttpHelpers.Put(
            $"{DinnersPath}/{dinnerId}/venue",
            DinnerTestData.Venue(),
            _factory.CreateToken(otherHostId, "HOST")));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Dinner.NotOwner"));
        Assert.NotNull(_factory.Dinners.Dinners[dinnerId].Venue);
    }

    [Fact]
    public async Task CompleteDinner_ByOwner_MarksDinnerCompleted()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var dinnerId = await DinnerTestData.CreatePublishedDinnerAsync(client, token);

        using var response = await client.SendAsync(
            HttpHelpers.Post($"{DinnersPath}/{dinnerId}/complete", null, token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(response))
        {
            Assert.Equal("COMPLETED", json.RootElement.GetProperty("status").GetString());
        }

        Assert.Equal(DinnerStatus.Completed, _factory.Dinners.Dinners[dinnerId].Status);
    }

    [Fact]
    public async Task CompleteDinner_ByAnotherHost_Returns409()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        var otherHostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var dinnerId = await DinnerTestData.CreatePublishedDinnerAsync(client, token);

        using var response = await client.SendAsync(HttpHelpers.Post(
            $"{DinnersPath}/{dinnerId}/complete",
            null,
            _factory.CreateToken(otherHostId, "HOST")));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(response, "Dinner.NotOwner"));
        Assert.Equal(DinnerStatus.Published, _factory.Dinners.Dinners[dinnerId].Status);
    }

    [Fact]
    public async Task ListHostDinners_IsScopedToTokenHost()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        var otherHostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var dinnerId = await DinnerTestData.CreatePublishedDinnerAsync(client, token, "My dinner");
        await DinnerTestData.CreatePublishedDinnerAsync(
            client, _factory.CreateToken(otherHostId, "HOST"), "Other dinner");

        using var response = await client.SendAsync(HttpHelpers.Get("/api/v1/host/dinners", token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = await HttpHelpers.ReadJsonAsync(response);
        var dinner = Assert.Single(json.RootElement.EnumerateArray());
        Assert.Equal(dinnerId, Guid.Parse(dinner.GetProperty("id").GetString()!));
        Assert.Equal("My dinner", dinner.GetProperty("title").GetString());
        Assert.Equal("PUBLISHED", dinner.GetProperty("status").GetString());
        Assert.Equal(6, dinner.GetProperty("availableSlots").GetInt32());
    }

    [Fact]
    public async Task ListDinnerBookings_EnforcesDinnerOwnership()
    {
        _factory.Reset();
        var hostId = _factory.SeedUser(roles: [Role.Host]);
        var otherHostId = _factory.SeedUser(roles: [Role.Host]);
        using var client = _factory.CreateClient();
        var token = _factory.CreateToken(hostId, "HOST");
        var dinnerId = await DinnerTestData.CreatePublishedDinnerAsync(client, token);

        using var owned = await client.SendAsync(
            HttpHelpers.Get($"{DinnersPath}/{dinnerId}/bookings", token));
        Assert.Equal(HttpStatusCode.OK, owned.StatusCode);
        using (var json = await HttpHelpers.ReadJsonAsync(owned))
        {
            Assert.Empty(json.RootElement.EnumerateArray());
        }

        using var other = await client.SendAsync(HttpHelpers.Get(
            $"{DinnersPath}/{dinnerId}/bookings",
            _factory.CreateToken(otherHostId, "HOST")));
        Assert.Equal(HttpStatusCode.Conflict, other.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(other, "Dinner.NotOwner"));

        using var missing = await client.SendAsync(
            HttpHelpers.Get($"{DinnersPath}/{Guid.NewGuid()}/bookings", token));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.True(await HttpHelpers.HasErrorCodeAsync(missing, "Dinner.NotFound"));
    }
}
