using System.Reflection;
using Asp.Versioning;
using BlaBlaDinner.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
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
            typeof(AdminController),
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
    public void AdminController_RequiresAdminRole()
    {
        // ApiController also carries [Authorize], so the inherited attribute is present too.
        var attributes = typeof(AdminController).GetCustomAttributes<AuthorizeAttribute>(inherit: true);

        Assert.Contains(attributes, attribute => attribute.Roles == "ADMIN");
    }

    [Fact]
    public void AdminController_ExposesTheSevenAdminRoutes()
    {
        var actions = typeof(AdminController)
            .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Where(method => method.DeclaringType == typeof(AdminController))
            .ToDictionary(
                method => method.Name,
                method => method.GetCustomAttribute<HttpPostAttribute>()?.Template);

        Assert.Equal(7, actions.Count);
        Assert.Equal("admin/users/{id:guid}/suspend", actions["SuspendUser"]);
        Assert.Equal("admin/users/{id:guid}/reinstate", actions["ReinstateUser"]);
        Assert.Equal("admin/users/{id:guid}/grant-admin", actions["GrantAdminRole"]);
        Assert.Equal("admin/hosts/{id:guid}/verify", actions["VerifyHost"]);
        Assert.Equal("admin/hosts/{id:guid}/revoke", actions["RevokeHostVerification"]);
        Assert.Equal("admin/reviews/{id:guid}/hide", actions["HideReview"]);
        Assert.Equal("admin/reviews/{id:guid}/restore", actions["RestoreReview"]);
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
