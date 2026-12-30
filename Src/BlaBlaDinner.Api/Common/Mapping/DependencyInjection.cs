using System.Reflection;
using Mapster;
using MapsterMapper;

namespace BlaBlaDinner.Api.Common.Mapping;

public static class DependencyInjection
{
    private static readonly object ConfigurationLock = new();
    private static bool _configured;

    public static IServiceCollection AddMappings(this IServiceCollection services)
    {
        var config = TypeAdapterConfig.GlobalSettings;

        // GlobalSettings is process-wide; guard registration/compilation so concurrent host
        // startup (for example multiple WebApplicationFactory instances in tests) never
        // mutates the rule map while another host is compiling/using it.
        lock (ConfigurationLock)
        {
            if (!_configured)
            {
                config.Scan(Assembly.GetExecutingAssembly());
                config.Compile();
                _configured = true;
            }
        }

        services.AddSingleton(config);
        services.AddScoped<IMapper, ServiceMapper>();

        return services;
    }
}
