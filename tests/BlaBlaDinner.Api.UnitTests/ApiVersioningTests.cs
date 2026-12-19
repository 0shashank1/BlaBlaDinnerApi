using System.Reflection;
using Asp.Versioning;
using BlaBlaDinner.Api.Controllers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BlaBlaDinner.Api.UnitTests;

public class ApiVersioningTests
{
    [Fact]
    public void Controllers_DeclareVersionOneAndVersionedRoutes()
    {
        Type[] controllers =
        [
            typeof(AuthenticationController),
            typeof(IdentityController),
            typeof(MenusController),
            typeof(DinnersController),
            typeof(DiscoveryController),
            typeof(BookingsController),
            typeof(ReviewsController),
            typeof(RatingsController),
            typeof(ProfileController),
            typeof(PublicHostProfileController)
        ];

        foreach (var controller in controllers)
        {
            var apiVersion = controller.GetCustomAttribute<ApiVersionAttribute>();
            Assert.NotNull(apiVersion);
            Assert.Contains(new ApiVersion(1, 0), apiVersion.Versions);

            var route = controller.GetCustomAttribute<RouteAttribute>();
            Assert.NotNull(route);
            Assert.True(
                route.Template == "api/v{version:apiVersion}" ||
                route.Template!.StartsWith("api/v{version:apiVersion}/"),
                $"Unexpected route template: {route.Template}");
        }
    }

    [Fact]
    public void AddPresentation_ConfiguresUrlSegmentVersioning()
    {
        var services = new ServiceCollection();
        services.AddPresentation();

        var options = services.BuildServiceProvider()
            .GetRequiredService<IOptions<ApiVersioningOptions>>()
            .Value;

        Assert.Equal(new ApiVersion(1, 0), options.DefaultApiVersion);
        Assert.False(options.AssumeDefaultVersionWhenUnspecified);
        Assert.True(options.ReportApiVersions);
        Assert.IsType<UrlSegmentApiVersionReader>(options.ApiVersionReader);
    }
}
