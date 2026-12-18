using Asp.Versioning;
using BlaBlaDinner.Api.Common.Errors;
using BlaBlaDinner.Api.Common.Mapping;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace BlaBlaDinner.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddControllers();
        services
            .AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1, 0);
                options.AssumeDefaultVersionWhenUnspecified = false;
                options.ReportApiVersions = true;
                options.ApiVersionReader = new UrlSegmentApiVersionReader();
            })
            .AddMvc();

        services.AddSingleton<ProblemDetailsFactory, BlaBlaDinnerProblemDetailsFactory>();
        services.AddMappings();

        return services;
    }
}
