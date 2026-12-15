

using Microsoft.AspNetCore.Mvc.Infrastructure;
using BlaBlaDinner.Api.Common.Errors;
using BlaBlaDinner.Api.Common.Mapping;

namespace BlaBlaDinner.Api;

public static class DependencyInjection
{

    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        // error handling through filters.
        // builder.Services.AddControllers(options => options.Filters.Add<ErrorHandlingFilterAttrbute>());

        services.AddControllers();

        services.AddSingleton<ProblemDetailsFactory, BlaBlaDinnerProblemDetailsFactory>();

        services.AddMappings();

        return services;
    }
}
