using System.Net;
using BlaBlaDinner.Api.IntegrationTests.Infrastructure;
using Xunit;

namespace BlaBlaDinner.Api.IntegrationTests;

/// <summary>
/// Shared payload builders and HTTP flows for dinner tests. The flows go through the same public
/// endpoints a real host uses so each test exercises routing, validation and MediatR end to end.
/// </summary>
internal static class DinnerTestData
{
    public const double HyderabadLatitude = 17.385;
    public const double HyderabadLongitude = 78.486;

    public static (DateTime Start, DateTime End, DateTime BookingCloses) Times() =>
        (DateTime.UtcNow.AddHours(24), DateTime.UtcNow.AddHours(26), DateTime.UtcNow.AddHours(22));

    public static object Menu(string title = "Autumn menu") => new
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

    public static object Draft(
        Guid menuId,
        string title = "Autumn dinner",
        object? schedule = null,
        object? capacity = null,
        object? price = null,
        object? bookingPolicy = null,
        object? cancellationPolicy = null)
    {
        var times = Times();
        return new
        {
            menuId,
            title,
            description = "An evening of seasonal food",
            schedule = schedule ?? Schedule(times.Start, times.End, times.BookingCloses),
            capacity = capacity ?? Capacity(),
            pricePerSlot = price ?? Money(),
            bookingPolicy = bookingPolicy ?? BookingPolicy(),
            cancellationPolicy = cancellationPolicy ?? CancellationPolicy()
        };
    }

    public static object Schedule(DateTime start, DateTime end, DateTime bookingCloses) => new
    {
        startAtUtc = start,
        endAtUtc = end,
        timeZone = "Asia/Kolkata",
        bookingClosesAtUtc = bookingCloses
    };

    public static object Venue(double latitude = HyderabadLatitude, double longitude = HyderabadLongitude) => new
    {
        address = new
        {
            line1 = "12 Lake View Road",
            line2 = (string?)null,
            locality = "Banjara Hills",
            city = "Hyderabad",
            region = "Telangana",
            postalCode = "500034",
            countryCode = "IN"
        },
        geoPoint = new { latitude, longitude },
        publicAreaRadiusMeters = 500,
        accessNotes = "Ring the bell at the gate"
    };

    public static object Capacity(
        int totalSlots = 6, int minSlotsPerBooking = 1, int maxSlotsPerBooking = 4) => new
    {
        totalSlots,
        minSlotsPerBooking,
        maxSlotsPerBooking
    };

    public static object Money(int amount = 2500, string currency = "INR") => new
    {
        amount,
        currency
    };

    public static object BookingPolicy(string mode = "INSTANT", int? approvalTimeoutHours = null) => new
    {
        mode,
        approvalTimeoutHours
    };

    public static object CancellationPolicy(
        string type = "MODERATE", int freeCancellationHoursBeforeStart = 48) => new
    {
        type,
        freeCancellationHoursBeforeStart
    };

    public static object Policies(
        string mode = "INSTANT",
        string cancellationType = "MODERATE",
        string[]? cuisineTags = null,
        string[]? dietaryTags = null) => new
    {
        bookingPolicy = BookingPolicy(mode),
        cancellationPolicy = CancellationPolicy(cancellationType),
        houseRules = new[] { "No shoes indoors" },
        dietaryTags = dietaryTags ?? ["VEGETARIAN"],
        cuisineTags = cuisineTags ?? ["HYDERABADI"]
    };

    public static async Task<Guid> CreateActiveMenuAsync(
        HttpClient client, string token, string title = "Autumn menu")
    {
        using var create = await client.SendAsync(
            HttpHelpers.Post("/api/v1/menus", Menu(title), token));
        Assert.Equal(HttpStatusCode.OK, create.StatusCode);
        Guid menuId;
        using (var json = await HttpHelpers.ReadJsonAsync(create))
        {
            menuId = json.RootElement.GetProperty("id").GetGuid();
        }

        using var activate = await client.SendAsync(
            HttpHelpers.Post($"/api/v1/menus/{menuId}/activate", null, token));
        Assert.Equal(HttpStatusCode.OK, activate.StatusCode);
        return menuId;
    }

    public static async Task<Guid> CreatePublishedDinnerAsync(
        HttpClient client,
        string token,
        string title = "Autumn dinner",
        string[]? cuisineTags = null,
        string[]? dietaryTags = null,
        string bookingMode = "INSTANT",
        int priceAmount = 2500,
        int totalSlots = 6,
        double startInHours = 24,
        double latitude = HyderabadLatitude,
        double longitude = HyderabadLongitude)
    {
        var start = DateTime.UtcNow.AddHours(startInHours);
        var schedule = Schedule(start, start.AddHours(2), start.AddHours(-2));
        var menuId = await CreateActiveMenuAsync(client, token, $"{title} menu");
        using var draft = await client.SendAsync(
            HttpHelpers.Post(
                "/api/v1/dinners",
                Draft(menuId, title, schedule: schedule, capacity: Capacity(totalSlots), price: Money(priceAmount)),
                token));
        Assert.Equal(HttpStatusCode.OK, draft.StatusCode);
        Guid dinnerId;
        using (var json = await HttpHelpers.ReadJsonAsync(draft))
        {
            dinnerId = json.RootElement.GetProperty("id").GetGuid();
        }

        using var venue = await client.SendAsync(
            HttpHelpers.Put($"/api/v1/dinners/{dinnerId}/venue", Venue(latitude, longitude), token));
        Assert.Equal(HttpStatusCode.OK, venue.StatusCode);

        using var policies = await client.SendAsync(HttpHelpers.Put(
            $"/api/v1/dinners/{dinnerId}/policies",
            Policies(bookingMode, cuisineTags: cuisineTags, dietaryTags: dietaryTags),
            token));
        Assert.Equal(HttpStatusCode.OK, policies.StatusCode);

        using var publish = await client.SendAsync(
            HttpHelpers.Post($"/api/v1/dinners/{dinnerId}/publish", null, token));
        Assert.Equal(HttpStatusCode.OK, publish.StatusCode);
        return dinnerId;
    }
}
