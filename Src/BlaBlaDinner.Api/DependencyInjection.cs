using BlaBlaDinner.Api.Common.Errors;
using BlaBlaDinner.Api.Common.Mapping;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace BlaBlaDinner.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddControllers();
        services.AddSingleton<ProblemDetailsFactory, BlaBlaDinnerProblemDetailsFactory>();
        services.AddMappings();

        return services;
    }
}
