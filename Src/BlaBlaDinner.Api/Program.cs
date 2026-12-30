using BlaBlaDinner.Api;
using BlaBlaDinner.Application;
using BlaBlaDinner.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
{
    builder.Services
        .AddPresentation()
        .AddApplication()
        .AddInfrastructure(builder.Configuration);
}

var app = builder.Build();
{
    app.UseExceptionHandler("/error");
    app.UseHttpsRedirection();
    app.UseResponseCaching();
    app.UseRateLimiter();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();
    app.Run();
}

// Exposed so WebApplicationFactory<Program> can bootstrap the API from integration tests.
public partial class Program { }
